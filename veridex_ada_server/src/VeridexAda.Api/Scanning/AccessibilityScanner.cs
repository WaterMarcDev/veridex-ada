using Microsoft.Playwright;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Security;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VeridexAda.Api.Scanning;

public class AccessibilityScanner : IAsyncDisposable
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private string? _cachedAxeScript;
    private readonly SemaphoreSlim _semaphore = new(3, 3); // Max 3 concurrent scans
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _disposed;

    public async Task EnsureInitializedAsync()
    {
        if (_browser != null && _browser.IsConnected) return;
        await _initLock.WaitAsync();
        try
        {
            if (_browser != null && _browser.IsConnected) return;
            if (_browser != null)
            {
                try { await _browser.DisposeAsync(); } catch { }
                _browser = null;
            }
            await InitializeAsync();
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = new[] { 
                "--no-sandbox", 
                "--disable-setuid-sandbox",
                "--disable-dev-shm-usage",
                "--disable-gpu"
            }
        });

        // 1. Try loading axe-core directly from embedded assembly resources (zero network latency, 100% offline ready)
        try
        {
            var assembly = typeof(AccessibilityScanner).Assembly;
            using var resourceStream = assembly.GetManifestResourceStream("VeridexAda.Api.Resources.axe.min.js");
            if (resourceStream != null)
            {
                using var reader = new StreamReader(resourceStream);
                _cachedAxeScript = await reader.ReadToEndAsync();
            }
        }
        catch
        {
            // Fallback if resource stream fails
        }

        // 2. Fallback to CDN fetch if embedded resource is missing
        if (string.IsNullOrEmpty(_cachedAxeScript))
        {
            try
            {
                using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                _cachedAxeScript = await httpClient.GetStringAsync("https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js");
            }
            catch
            {
                // Fallback will load via URL tag if CDN fetch at startup was unavailable
            }
        }
    }

    public async Task<ScanResult> ScanUrlAsync(
        string url,
        int maxPages = 1,
        string? standard = "all",
        CancellationToken cancellationToken = default,
        IProgress<ScanProgress>? progress = null,
        bool allowPrivateNetworks = false,
        ScanAuthConfig? auth = null)
    {
        var targetMaxPages = Math.Clamp(maxPages, 1, 50);

        if (_semaphore.CurrentCount == 0)
        {
            progress?.Report(new ScanProgress
            {
                Stage = "queued",
                Message = "Waiting for an available Chromium worker...",
                Percent = 5,
                MaxPages = targetMaxPages,
                CurrentUrl = url
            });
        }

        await _semaphore.WaitAsync(cancellationToken);
        
        try
        {
            if (_browser == null || !_browser.IsConnected)
            {
                progress?.Report(new ScanProgress
                {
                    Stage = "initializing",
                    Message = "Starting headless Chromium engine...",
                    Percent = 10,
                    MaxPages = targetMaxPages,
                    CurrentUrl = url
                });
                await EnsureInitializedAsync();
            }

            if (_browser == null)
            {
                throw new InvalidOperationException("Browser engine failed to initialize.");
            }

            var targetStandard = string.IsNullOrWhiteSpace(standard) ? "all" : standard.Trim().ToLowerInvariant();
            string[]? targetTags = targetStandard switch
            {
                "wcag2aa" => new[] { "wcag2a", "wcag2aa" },
                "wcag21aa" => new[] { "wcag2a", "wcag2aa", "wcag21a", "wcag21aa" },
                "wcag22aa" => new[] { "wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa" },
                "section508" => new[] { "section508" },
                _ => null // default: run all default rules
            };

            var overallStopwatch = Stopwatch.StartNew();
            
            // Validate URL
            var validation = UrlValidator.ValidateUrl(url, allowPrivateNetworks);
            if (!validation.IsValid)
            {
                throw new InvalidOperationException(validation.ErrorMessage);
            }

            var validatedUri = validation.ValidatedUri!;

            progress?.Report(new ScanProgress
            {
                Stage = "initializing",
                Message = "Opening isolated browser context...",
                Percent = 14,
                PagesDiscovered = 1,
                MaxPages = targetMaxPages,
                CurrentUrl = validatedUri.ToString()
            });

            var authMode = AuthWallHelper.NormalizeAuthMode(auth?.Type);

            // Create isolated browser context (with optional StorageState for SPA/session auth)
            var contextOptions = new BrowserNewContextOptions
            {
                JavaScriptEnabled = true,
                IgnoreHTTPSErrors = false,
                UserAgent = "VeridexADA-Scanner/1.0 (Accessibility Audit Bot)"
            };
            if (authMode == "storageState")
            {
                if (string.IsNullOrWhiteSpace(auth?.StorageStateJson))
                {
                    throw new ArgumentException("StorageStateJson is required when auth type is 'storageState'.");
                }
                contextOptions.StorageState = auth.StorageStateJson;
            }

            var context = await _browser.NewContextAsync(contextOptions);

            try
            {
                await ConfigureContextAuthAsync(context, validatedUri, auth, authMode, allowPrivateNetworks, progress, targetMaxPages, cancellationToken);

                var queue = new Queue<string>();
                var initialClean = validatedUri.ToString().TrimEnd('/');
                queue.Enqueue(validatedUri.ToString());

                var enqueued = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { initialClean };
                var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var visitedLanded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var pageAuditResults = new List<PageAuditResult>();
                var requestedInitialWasAuth = AuthWallHelper.IsLikelyAuthUrl(validatedUri);
                var redirectedToLoginCount = 0;
                var blockedStatusCount = 0;
                var skippedDuplicatePagesCount = 0;
                Uri? sampleRedirectLoginUri = null;

                // When multi-page crawl is requested, attempt sitemap.xml URL discovery
                if (targetMaxPages > 1)
                {
                    progress?.Report(new ScanProgress
                    {
                        Stage = "sitemap",
                        Message = "Discovering site structure via sitemap.xml...",
                        Percent = 18,
                        PagesDiscovered = 1,
                        MaxPages = targetMaxPages,
                        CurrentUrl = validatedUri.ToString()
                    });

                    try
                    {
                        var sitemapUrls = await TryDiscoverSitemapUrlsAsync(validatedUri, targetMaxPages, cancellationToken, allowPrivateNetworks);
                        foreach (var sUrl in sitemapUrls)
                        {
                            var clean = sUrl.TrimEnd('/');
                            if (enqueued.Add(clean))
                            {
                                queue.Enqueue(sUrl);
                            }
                        }
                    }
                    catch
                    {
                        // Sitemap discovery is opportunistic; continue with standard link crawling
                    }
                }

                while (queue.Count > 0 && pageAuditResults.Count < targetMaxPages)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var currentUrl = queue.Dequeue();
                    var normalized = currentUrl.TrimEnd('/');
                    if (string.IsNullOrEmpty(normalized)) normalized = currentUrl;

                    if (!visited.Add(normalized))
                    {
                        continue;
                    }

                    // Re-validate each URL against SSRF policy
                    var pageValidation = UrlValidator.ValidateUrl(currentUrl, allowPrivateNetworks);
                    if (!pageValidation.IsValid)
                    {
                        continue;
                    }

                    var discoveredCount = Math.Clamp(enqueued.Count, pageAuditResults.Count + 1, targetMaxPages);
                    if (targetMaxPages > 1)
                    {
                        var pct = 20 + (int)Math.Round(72.0 * pageAuditResults.Count / discoveredCount);
                        progress?.Report(new ScanProgress
                        {
                            Stage = "auditing",
                            Message = $"Auditing page {pageAuditResults.Count + 1} of {discoveredCount} discovered...",
                            Percent = pct,
                            PagesCompleted = pageAuditResults.Count,
                            PagesDiscovered = discoveredCount,
                            MaxPages = targetMaxPages,
                            CurrentUrl = currentUrl
                        });
                    }

                    var subPage = await context.NewPageAsync();
                    try
                    {
                        subPage.SetDefaultTimeout(20000);
                        subPage.SetDefaultNavigationTimeout(25000);

                        var audit = await AuditPageAsync(
                            subPage,
                            currentUrl,
                            targetTags,
                            cancellationToken,
                            targetMaxPages == 1 ? progress : null,
                            allowPrivateNetworks,
                            visitedLanded);

                        if (audit.IsHttpBlocked)
                        {
                            blockedStatusCount++;
                        }
                        if (audit.RedirectedToAuth)
                        {
                            redirectedToLoginCount++;
                            sampleRedirectLoginUri ??= audit.LandedUri;
                        }
                        else if (audit.IsAuthPage && pageAuditResults.Count == 0 && !requestedInitialWasAuth)
                        {
                            // Initial target rendered a password login gate inline without URL path change
                            redirectedToLoginCount++;
                            sampleRedirectLoginUri ??= audit.LandedUri;
                        }

                        if (audit.DuplicateSkipped)
                        {
                            skippedDuplicatePagesCount++;
                            continue;
                        }

                        pageAuditResults.Add(audit);

                        // If multi-page scan requested, enqueue newly discovered internal links
                        if (targetMaxPages > 1)
                        {
                            foreach (var link in audit.DiscoveredLinks)
                            {
                                var cleanLink = link.TrimEnd('/');
                                if (enqueued.Add(cleanLink))
                                {
                                    queue.Enqueue(link);
                                }
                            }

                            var updatedDiscovered = Math.Clamp(enqueued.Count, pageAuditResults.Count, targetMaxPages);
                            var donePct = 20 + (int)Math.Round(72.0 * pageAuditResults.Count / Math.Max(1, updatedDiscovered));
                            progress?.Report(new ScanProgress
                            {
                                Stage = "auditing",
                                Message = $"Completed {pageAuditResults.Count} of {updatedDiscovered} pages...",
                                Percent = donePct,
                                PagesCompleted = pageAuditResults.Count,
                                PagesDiscovered = updatedDiscovered,
                                MaxPages = targetMaxPages,
                                CurrentUrl = currentUrl
                            });
                        }
                    }
                    catch (Exception)
                    {
                        // If root page fails, bubble error up. If secondary subpage fails, proceed with completed pages
                        if (pageAuditResults.Count == 0)
                        {
                            throw;
                        }
                    }
                    finally
                    {
                        await subPage.CloseAsync();
                    }
                }

                progress?.Report(new ScanProgress
                {
                    Stage = "aggregating",
                    Message = targetMaxPages > 1
                        ? $"Compiling report across {pageAuditResults.Count} pages..."
                        : "Compiling compliance score & violations...",
                    Percent = 95,
                    PagesCompleted = pageAuditResults.Count,
                    PagesDiscovered = Math.Clamp(enqueued.Count, pageAuditResults.Count, targetMaxPages),
                    MaxPages = targetMaxPages,
                    CurrentUrl = validatedUri.ToString()
                });

                overallStopwatch.Stop();

                var authWallDetected = redirectedToLoginCount > 0 || blockedStatusCount > 0;
                string? authWallReason = null;
                if (authWallDetected)
                {
                    var loginPathHint = sampleRedirectLoginUri != null
                        ? sampleRedirectLoginUri.AbsolutePath
                        : "/login";
                    if (blockedStatusCount > 0 && redirectedToLoginCount == 0)
                    {
                        authWallReason = $"{blockedStatusCount} page(s) returned HTTP 401/403 authorization errors. Provide scan credentials or a session token to audit protected views.";
                    }
                    else
                    {
                        var dedupNote = skippedDuplicatePagesCount > 0
                            ? $" Skipped {skippedDuplicatePagesCount} duplicate login redirect(s) to avoid skewing the score."
                            : "";
                        authWallReason = $"{redirectedToLoginCount} requested URL(s) redirected to the login gate ({loginPathHint}). Only public/login UI could be audited without credentials.{dedupNote}";
                    }
                }

                return AggregateResults(
                    pageAuditResults,
                    overallStopwatch.Elapsed.TotalSeconds,
                    targetStandard,
                    authWallDetected,
                    authWallReason,
                    redirectedToLoginCount,
                    skippedDuplicatePagesCount,
                    authMode);
            }
            finally
            {
                await context.CloseAsync();
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task ConfigureContextAuthAsync(
        IBrowserContext context,
        Uri targetUri,
        ScanAuthConfig? auth,
        string? authMode,
        bool allowPrivateNetworks,
        IProgress<ScanProgress>? progress,
        int targetMaxPages,
        CancellationToken cancellationToken)
    {
        if (auth == null || string.IsNullOrEmpty(authMode))
        {
            return;
        }

        if (authMode == "cookie")
        {
            if (string.IsNullOrWhiteSpace(auth.CookieHeader))
            {
                throw new ArgumentException("CookieHeader is required when auth type is 'cookie'.");
            }
            var cookies = AuthWallHelper.ParseCookieHeader(auth.CookieHeader, targetUri);
            if (cookies.Count == 0)
            {
                throw new ArgumentException("Could not parse any valid cookies from CookieHeader.");
            }
            await context.AddCookiesAsync(cookies);
            return;
        }

        if (authMode == "bearer")
        {
            if (string.IsNullOrWhiteSpace(auth.BearerToken))
            {
                throw new ArgumentException("BearerToken is required when auth type is 'bearer'.");
            }
            var token = auth.BearerToken.Trim();
            if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                token = token[7..].Trim();
            }

            // Inject Authorization header ONLY on same-origin requests so third-party CDNs never receive it.
            var targetAuthority = targetUri.GetLeftPart(UriPartial.Authority);
            await context.RouteAsync("**/*", async route =>
            {
                if (Uri.TryCreate(route.Request.Url, UriKind.Absolute, out var reqUri) &&
                    string.Equals(reqUri.GetLeftPart(UriPartial.Authority), targetAuthority, StringComparison.OrdinalIgnoreCase))
                {
                    var headers = new Dictionary<string, string>(route.Request.Headers, StringComparer.OrdinalIgnoreCase)
                    {
                        ["Authorization"] = $"Bearer {token}"
                    };
                    await route.ContinueAsync(new RouteContinueOptions { Headers = headers });
                }
                else
                {
                    await route.ContinueAsync();
                }
            });
            return;
        }

        if (authMode == "form")
        {
            if (string.IsNullOrWhiteSpace(auth.Username) || string.IsNullOrWhiteSpace(auth.Password))
            {
                throw new ArgumentException("Username and Password are required when auth type is 'form'.");
            }

            var loginUri = targetUri;
            if (!string.IsNullOrWhiteSpace(auth.LoginUrl))
            {
                var loginValidation = UrlValidator.ValidateUrl(auth.LoginUrl, allowPrivateNetworks);
                if (!loginValidation.IsValid)
                {
                    throw new InvalidOperationException($"Invalid login URL: {loginValidation.ErrorMessage}");
                }
                loginUri = loginValidation.ValidatedUri!;
            }

            progress?.Report(new ScanProgress
            {
                Stage = "authenticating",
                Message = "Signing in with provided test credentials...",
                Percent = 16,
                PagesDiscovered = 1,
                MaxPages = targetMaxPages,
                CurrentUrl = loginUri.ToString()
            });

            await PerformFormLoginAsync(context, loginUri, auth, allowPrivateNetworks, cancellationToken);
        }
    }

    private static async Task PerformFormLoginAsync(
        IBrowserContext context,
        Uri loginUri,
        ScanAuthConfig auth,
        bool allowPrivateNetworks,
        CancellationToken cancellationToken)
    {
        var page = await context.NewPageAsync();
        page.SetDefaultTimeout(15000);
        page.SetDefaultNavigationTimeout(25000);

        try
        {
            await page.GotoAsync(loginUri.ToString(), new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = 25000
            });

            try { await page.WaitForLoadStateAsync(LoadState.Load, new PageWaitForLoadStateOptions { Timeout = 5000 }); } catch (TimeoutException) { }
            try { await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 1500 }); } catch (TimeoutException) { }

            if (Uri.TryCreate(page.Url, UriKind.Absolute, out var landedLoginUri))
            {
                var redirectCheck = UrlValidator.ValidateRedirectDestination(landedLoginUri, allowPrivateNetworks);
                if (!redirectCheck.IsValid)
                {
                    throw new InvalidOperationException($"Login redirect blocked: {redirectCheck.ErrorMessage}");
                }
            }

            var passSelector = !string.IsNullOrWhiteSpace(auth.PasswordSelector)
                ? auth.PasswordSelector.Trim()
                : "input[type='password']:visible";
            var passLocator = page.Locator(passSelector).First;

            try
            {
                await passLocator.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 5000 });
            }
            catch (TimeoutException)
            {
                if (!AuthWallHelper.IsLikelyAuthUrl(new Uri(page.Url)))
                {
                    return; // Already authenticated (session did not show a login prompt)
                }
                throw new InvalidOperationException($"Could not locate a visible password input on {page.Url}. Specify a custom PasswordSelector if needed.");
            }

            var userLocator = await ResolveUsernameLocatorAsync(page, auth.UsernameSelector);
            if (userLocator == null)
            {
                throw new InvalidOperationException($"Could not locate a visible username or email input on {page.Url}. Specify a custom UsernameSelector if needed.");
            }

            var preLoginUrl = new Uri(page.Url);
            await userLocator.FillAsync(auth.Username!);
            await passLocator.FillAsync(auth.Password!);

            await SubmitLoginFormAsync(page, passLocator, auth.SubmitSelector);

            // Wait for either URL departure from login path or disappearance of password field (SPA login)
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (DateTime.UtcNow < deadline)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Delay(350, cancellationToken);

                try { await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 800 }); } catch (TimeoutException) { }

                var currentUri = new Uri(page.Url);
                var stillVisiblePassword = await page.Locator("input[type='password']:visible").CountAsync() > 0;
                var leftLoginPath = AuthWallHelper.PathsDifferIgnoringTrailingSlash(preLoginUrl, currentUri) &&
                                    !AuthWallHelper.IsLikelyAuthUrl(currentUri);

                if (leftLoginPath || !stillVisiblePassword)
                {
                    return;
                }
            }

            string? pageAlert = null;
            try
            {
                var alertLoc = page.Locator("[role='alert']:visible, .auth-error:visible, .error-message:visible").First;
                if (await alertLoc.CountAsync() > 0)
                {
                    pageAlert = (await alertLoc.InnerTextAsync()).Trim();
                }
            }
            catch { }

            var details = string.IsNullOrWhiteSpace(pageAlert)
                ? "still on login form after submitting."
                : $"site reported: \"{pageAlert}\".";
            throw new InvalidOperationException($"Automated login failed ({details}) Verify your test credentials and Login URL.");
        }
        finally
        {
            await page.CloseAsync();
        }
    }

    private static async Task<ILocator?> ResolveUsernameLocatorAsync(IPage page, string? customSelector)
    {
        if (!string.IsNullOrWhiteSpace(customSelector))
        {
            var custom = page.Locator(customSelector.Trim()).First;
            return await custom.CountAsync() > 0 ? custom : null;
        }

        var candidates = new[]
        {
            "input[type='email']:visible",
            "input[autocomplete*='email' i]:visible",
            "input[autocomplete*='username' i]:visible",
            "input[name*='email' i]:visible",
            "input[name*='user' i]:visible",
            "input[id*='email' i]:visible",
            "input[id*='user' i]:visible",
            "input[type='text']:visible"
        };

        foreach (var selector in candidates)
        {
            var locator = page.Locator(selector).First;
            if (await locator.CountAsync() > 0)
            {
                return locator;
            }
        }

        return null;
    }

    private static async Task SubmitLoginFormAsync(IPage page, ILocator passLocator, string? customSubmitSelector)
    {
        if (!string.IsNullOrWhiteSpace(customSubmitSelector))
        {
            await page.Locator(customSubmitSelector.Trim()).First.ClickAsync();
            return;
        }

        var candidates = new[]
        {
            "button[type='submit']:visible",
            "input[type='submit']:visible",
            "button:has-text('Sign In'):visible",
            "button:has-text('Log In'):visible",
            "button:has-text('Login'):visible",
            "button:has-text('Continue'):visible"
        };

        foreach (var selector in candidates)
        {
            var btn = page.Locator(selector).First;
            if (await btn.CountAsync() > 0)
            {
                await btn.ClickAsync();
                return;
            }
        }

        await passLocator.PressAsync("Enter");
    }

    private async Task<PageAuditResult> AuditPageAsync(
        IPage page,
        string targetUrl,
        string[]? targetTags,
        CancellationToken cancellationToken,
        IProgress<ScanProgress>? singlePageProgress = null,
        bool allowPrivateNetworks = false,
        HashSet<string>? visitedLandedUrls = null)
    {
        var pageStopwatch = Stopwatch.StartNew();

        singlePageProgress?.Report(new ScanProgress
        {
            Stage = "auditing",
            Message = "Navigating to target website...",
            Percent = 28,
            PagesCompleted = 0,
            PagesDiscovered = 1,
            MaxPages = 1,
            CurrentUrl = targetUrl
        });

        var response = await page.GotoAsync(targetUrl, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = 25000
        });

        if (response == null)
        {
            throw new InvalidOperationException($"Failed to load page: {targetUrl}");
        }

        singlePageProgress?.Report(new ScanProgress
        {
            Stage = "auditing",
            Message = "Waiting for DOM and dynamic content...",
            Percent = 48,
            PagesCompleted = 0,
            PagesDiscovered = 1,
            MaxPages = 1,
            CurrentUrl = page.Url
        });

        try
        {
            await page.WaitForLoadStateAsync(LoadState.Load, new PageWaitForLoadStateOptions { Timeout = 5000 });
        }
        catch (TimeoutException) { }

        try
        {
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 1500 });
        }
        catch (TimeoutException) { }

        await Task.Delay(250, cancellationToken);

        // Validate redirect destinations
        var finalUrl = page.Url;
        var requestedUri = new Uri(targetUrl);
        var finalUri = new Uri(finalUrl);
        if (finalUrl != targetUrl)
        {
            var redirectValidation = UrlValidator.ValidateRedirectDestination(finalUri, allowPrivateNetworks);
            if (!redirectValidation.IsValid)
            {
                throw new InvalidOperationException($"Redirect validation failed: {redirectValidation.ErrorMessage}");
            }
        }

        var passwordInputs = 0;
        try
        {
            passwordInputs = await page.Locator("input[type='password']:visible").CountAsync();
        }
        catch { }

        var isHttpBlocked = AuthWallHelper.IsHttpBlockedStatus(response.Status);
        var isAuthPage = AuthWallHelper.IsLikelyAuthUrl(finalUri) || passwordInputs > 0 || isHttpBlocked;
        var redirectedToAuth = AuthWallHelper.PathsDifferIgnoringTrailingSlash(requestedUri, finalUri) && isAuthPage;
        var canonicalLandedKey = AuthWallHelper.NormalizeLandedKey(finalUri, isAuthPage);

        if (visitedLandedUrls != null && !visitedLandedUrls.Add(canonicalLandedKey))
        {
            pageStopwatch.Stop();
            return new PageAuditResult(
                new PageMetadata { Title = targetUrl, Url = finalUrl, ScannedAt = DateTime.UtcNow },
                new AxeResults(),
                new List<string>(),
                pageStopwatch.Elapsed.TotalSeconds,
                LandedUri: finalUri,
                IsAuthPage: isAuthPage,
                RedirectedToAuth: redirectedToAuth,
                IsHttpBlocked: isHttpBlocked,
                DuplicateSkipped: true);
        }

        // Discover same-origin internal links
        var internalLinks = await page.EvaluateAsync<string[]>(@"
            () => {
                const origin = window.location.origin;
                const links = [];
                document.querySelectorAll('a[href]').forEach(a => {
                    try {
                        const parsed = new URL(a.href, window.location.href);
                        if (parsed.origin === origin && 
                            (parsed.protocol === 'http:' || parsed.protocol === 'https:')) {
                            const path = parsed.pathname.toLowerCase();
                            const isAsset = /\.(png|jpg|jpeg|gif|svg|webp|ico|css|js|woff|woff2|ttf|eot|pdf|zip|tar|gz|mp4|webm|mp3|wav|xml|json|txt)$/i.test(path);
                            if (!isAsset) {
                                let clean = parsed.origin + parsed.pathname.replace(/\/+$/, '');
                                if (!clean) clean = parsed.origin;
                                links.push(clean);
                            }
                        }
                    } catch(e) {}
                });
                return Array.from(new Set(links));
            }
        ");

        singlePageProgress?.Report(new ScanProgress
        {
            Stage = "auditing",
            Message = "Injecting and running axe-core accessibility rules...",
            Percent = 72,
            PagesCompleted = 0,
            PagesDiscovered = 1,
            MaxPages = 1,
            CurrentUrl = page.Url
        });

        // Inject axe-core
        await InjectAxeCoreAsync(page);

        // Run axe accessibility scan
        var axeResults = await RunAxeScanAsync(page, targetTags, cancellationToken);
        pageStopwatch.Stop();

        var title = await page.TitleAsync();
        var metadata = new PageMetadata
        {
            Title = string.IsNullOrWhiteSpace(title) ? targetUrl : title,
            Url = page.Url,
            ScannedAt = DateTime.UtcNow
        };

        return new PageAuditResult(
            metadata,
            axeResults,
            internalLinks?.ToList() ?? new List<string>(),
            pageStopwatch.Elapsed.TotalSeconds,
            LandedUri: finalUri,
            IsAuthPage: isAuthPage,
            RedirectedToAuth: redirectedToAuth,
            IsHttpBlocked: isHttpBlocked,
            DuplicateSkipped: false);
    }

    private async Task<List<string>> TryDiscoverSitemapUrlsAsync(Uri baseUri, int maxPages, CancellationToken cancellationToken, bool allowPrivateNetworks = false)
    {
        var discovered = new List<string>();
        try
        {
            var sitemapUri = new Uri(baseUri, "/sitemap.xml");
            var validation = UrlValidator.ValidateUrl(sitemapUri.ToString(), allowPrivateNetworks);
            if (!validation.IsValid) return discovered;

            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("VeridexADA-Scanner/1.0 (Accessibility Audit Bot)");

            var response = await httpClient.GetAsync(sitemapUri, cancellationToken);
            if (!response.IsSuccessStatusCode) return discovered;

            var xmlContent = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(xmlContent)) return discovered;

            var matches = System.Text.RegularExpressions.Regex.Matches(xmlContent, @"<loc>\s*(https?://[^<\s]+)\s*</loc>", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            var origin = baseUri.GetLeftPart(UriPartial.Authority);

            foreach (System.Text.RegularExpressions.Match match in matches)
            {
                if (discovered.Count >= maxPages) break;
                if (match.Success && match.Groups.Count > 1)
                {
                    var foundUrl = match.Groups[1].Value.Trim();
                    if (Uri.TryCreate(foundUrl, UriKind.Absolute, out var parsed) &&
                        string.Equals(parsed.GetLeftPart(UriPartial.Authority), origin, StringComparison.OrdinalIgnoreCase))
                    {
                        var path = parsed.AbsolutePath.ToLowerInvariant();
                        var isAsset = System.Text.RegularExpressions.Regex.IsMatch(path, @"\.(png|jpg|jpeg|gif|svg|webp|ico|css|js|woff|woff2|ttf|eot|pdf|zip|tar|gz|mp4|webm|mp3|wav|xml|json|txt)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                        if (!isAsset)
                        {
                            discovered.Add(foundUrl);
                        }
                    }
                }
            }
        }
        catch
        {
            // Silently ignore sitemap errors
        }

        return discovered;
    }

    private ScanResult AggregateResults(
        List<PageAuditResult> pageAudits,
        double totalDuration,
        string standard = "all",
        bool authWallDetected = false,
        string? authWallReason = null,
        int redirectedToLoginCount = 0,
        int skippedDuplicatePagesCount = 0,
        string? authenticatedModeUsed = null)
    {
        if (pageAudits.Count == 0)
        {
            throw new InvalidOperationException("No pages were successfully audited.");
        }

        var pageSummaries = new List<PageScanSummary>();
        var violationsMap = new Dictionary<string, Violation>();
        var passesMap = new Dictionary<string, Pass>();
        var incompleteMap = new Dictionary<string, Incomplete>();

        foreach (var audit in pageAudits)
        {
            var singleResult = TransformAxeResults(audit.AxeResults, audit.Metadata, audit.DurationSeconds, standard);
            pageSummaries.Add(new PageScanSummary
            {
                Url = audit.Metadata.Url,
                Title = audit.Metadata.Title,
                Score = singleResult.Score,
                ViolationCount = singleResult.ViolationCount,
                PassCount = singleResult.PassCount,
                ScanDurationSeconds = Math.Round(audit.DurationSeconds, 2)
            });

            // Merge violations with page-tagged node selectors
            foreach (var v in singleResult.Violations)
            {
                var pageLabel = GetPathOrUrl(audit.Metadata.Url);
                var pageTaggedNodes = v.Nodes.Select(n => new ViolationNode
                {
                    Html = n.Html,
                    Target = pageAudits.Count > 1 ? $"[{pageLabel}] {n.Target}" : n.Target,
                    FailureSummary = n.FailureSummary
                }).ToList();

                if (!violationsMap.TryGetValue(v.Id, out var existing))
                {
                    violationsMap[v.Id] = v with { Nodes = pageTaggedNodes };
                }
                else
                {
                    // Append nodes up to a reasonable cap
                    if (existing.Nodes.Count < 20)
                    {
                        existing.Nodes.AddRange(pageTaggedNodes.Take(20 - existing.Nodes.Count));
                    }
                }
            }

            // Merge passes
            foreach (var p in singleResult.Passes)
            {
                if (!passesMap.TryGetValue(p.Id, out var existing))
                {
                    passesMap[p.Id] = p;
                }
                else
                {
                    passesMap[p.Id] = existing with { NodeCount = existing.NodeCount + p.NodeCount };
                }
            }

            // Merge incomplete
            foreach (var inc in singleResult.Incomplete)
            {
                if (!incompleteMap.TryGetValue(inc.Id, out var existing))
                {
                    incompleteMap[inc.Id] = inc;
                }
                else
                {
                    incompleteMap[inc.Id] = existing with { NodeCount = existing.NodeCount + inc.NodeCount };
                }
            }
        }

        var overallScore = (int)Math.Round(pageSummaries.Average(p => p.Score));

        return new ScanResult
        {
            Score = overallScore,
            ScoringVersion = "1.0.0",
            Standard = standard,
            ViolationCount = violationsMap.Count,
            PassCount = passesMap.Count,
            IncompleteCount = incompleteMap.Count,
            Violations = violationsMap.Values.ToList(),
            Passes = passesMap.Values.ToList(),
            Incomplete = incompleteMap.Values.ToList(),
            Metadata = pageAudits[0].Metadata,
            ScanDurationSeconds = Math.Round(totalDuration, 2),
            ScannedPages = pageSummaries,
            AuthWallDetected = authWallDetected,
            AuthWallReason = authWallReason,
            RedirectedToLoginCount = redirectedToLoginCount,
            SkippedDuplicatePagesCount = skippedDuplicatePagesCount,
            AuthenticatedModeUsed = authenticatedModeUsed
        };
    }

    private static string GetPathOrUrl(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return string.IsNullOrEmpty(uri.PathAndQuery) || uri.PathAndQuery == "/" ? "/" : uri.PathAndQuery;
        }
        return url;
    }

    private record PageAuditResult(
        PageMetadata Metadata,
        AxeResults AxeResults,
        List<string> DiscoveredLinks,
        double DurationSeconds,
        Uri? LandedUri = null,
        bool IsAuthPage = false,
        bool RedirectedToAuth = false,
        bool IsHttpBlocked = false,
        bool DuplicateSkipped = false
    );

    private async Task InjectAxeCoreAsync(IPage page)
    {
        if (!string.IsNullOrEmpty(_cachedAxeScript))
        {
            await page.AddScriptTagAsync(new PageAddScriptTagOptions
            {
                Content = _cachedAxeScript
            });
        }
        else
        {
            await page.AddScriptTagAsync(new PageAddScriptTagOptions
            {
                Url = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js"
            });
        }

        // Wait for axe to be available
        await page.WaitForFunctionAsync("typeof axe !== 'undefined'");
    }

    private async Task<AxeResults> RunAxeScanAsync(IPage page, string[]? targetTags, CancellationToken cancellationToken)
    {
        var tagsJson = targetTags != null && targetTags.Length > 0 
            ? JsonSerializer.Serialize(targetTags) 
            : "null";

        // Run axe scan with optional standard tag filtering
        var resultsJson = await page.EvaluateAsync<string>($@"
            async () => {{
                const options = {{
                    resultTypes: ['violations', 'passes', 'incomplete']
                }};
                const tags = {tagsJson};
                if (tags && Array.isArray(tags) && tags.length > 0) {{
                    options.runOnly = {{
                        type: 'tag',
                        values: tags
                    }};
                }}
                const results = await axe.run(options);
                return JSON.stringify(results);
            }}
        ");

        var results = JsonSerializer.Deserialize<AxeResults>(resultsJson, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? throw new InvalidOperationException("Failed to parse axe results");

        return results;
    }

    private ScanResult TransformAxeResults(AxeResults axeResults, PageMetadata metadata, double scanDuration, string standard = "all")
    {
        var violations = axeResults.Violations.Select(v => new Violation
        {
            Id = v.Id,
            Impact = v.Impact ?? "unknown",
            Description = v.Description,
            Help = v.Help,
            HelpUrl = v.HelpUrl,
            Tags = v.Tags,
            Nodes = v.Nodes.Take(10).Select(n => new ViolationNode // Limit to 10 nodes per violation
            {
                Html = TruncateHtml(n.Html, 500),
                Target = string.Join(", ", n.Target),
                FailureSummary = n.FailureSummary ?? "No summary available"
            }).ToList()
        }).ToList();

        var passes = axeResults.Passes.Select(p => new Pass
        {
            Id = p.Id,
            Description = p.Description,
            Help = p.Help,
            NodeCount = p.Nodes.Count
        }).ToList();

        var incomplete = axeResults.Incomplete.Select(i => new Incomplete
        {
            Id = i.Id,
            Impact = i.Impact ?? "unknown",
            Description = i.Description,
            Help = i.Help,
            NodeCount = i.Nodes.Count
        }).ToList();

        var score = CalculateScore(violations, passes, incomplete);

        return new ScanResult
        {
            Score = score,
            ScoringVersion = "1.0.0",
            Standard = standard,
            ViolationCount = violations.Count,
            PassCount = passes.Count,
            IncompleteCount = incomplete.Count,
            Violations = violations,
            Passes = passes,
            Incomplete = incomplete,
            Metadata = metadata,
            ScanDurationSeconds = Math.Round(scanDuration, 2)
        };
    }

    private int CalculateScore(List<Violation> violations, List<Pass> passes, List<Incomplete> incomplete)
    {
        // Scoring algorithm v1.0.0
        // This is a transparent heuristic, not an official WCAG/ADA score
        
        // Base score starts at 100
        double score = 100.0;

        // Deduct points based on violation severity
        foreach (var violation in violations)
        {
            var deduction = violation.Impact.ToLowerInvariant() switch
            {
                "critical" => 10.0,
                "serious" => 5.0,
                "moderate" => 2.0,
                "minor" => 0.5,
                _ => 1.0
            };

            // Multiply by number of affected nodes (up to 5 nodes count)
            var nodeCount = Math.Min(violation.Nodes.Count, 5);
            score -= deduction * nodeCount;
        }

        // Small deduction for incomplete checks (indicates potential issues)
        score -= incomplete.Count * 0.2;

        // Ensure score doesn't go below 0
        score = Math.Max(0, score);

        // Round to nearest integer
        return (int)Math.Round(score);
    }

    private string TruncateHtml(string html, int maxLength)
    {
        if (html.Length <= maxLength)
        {
            return html;
        }

        return html.Substring(0, maxLength) + "...";
    }

    public async Task<byte[]> RenderHtmlToPdfAsync(string htmlContent, CancellationToken cancellationToken = default)
    {
        if (_browser == null)
        {
            await EnsureInitializedAsync();
        }

        if (_browser == null)
        {
            throw new InvalidOperationException("Scanner not initialized and browser could not be launched.");
        }

        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            var context = await _browser.NewContextAsync();
            try
            {
                var page = await context.NewPageAsync();
                try
                {
                    await page.SetContentAsync(htmlContent, new PageSetContentOptions
                    {
                        WaitUntil = WaitUntilState.Load
                    });

                    return await page.PdfAsync(new PagePdfOptions
                    {
                        Format = "A4",
                        PrintBackground = true,
                        DisplayHeaderFooter = true,
                        HeaderTemplate = "<div style=\"font-size: 8px; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; color: #94a3b8; width: 100%; text-align: right; padding-right: 15mm;\">VeriDex ADA Compliance Audit Report</div>",
                        FooterTemplate = "<div style=\"font-size: 8px; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; color: #94a3b8; width: 100%; text-align: center;\">Page <span class=\"pageNumber\"></span> of <span class=\"totalPages\"></span> • Confidential</div>",
                        Margin = new Margin
                        {
                            Top = "18mm",
                            Bottom = "18mm",
                            Left = "14mm",
                            Right = "14mm"
                        }
                    });
                }
                finally
                {
                    await page.CloseAsync();
                }
            }
            finally
            {
                await context.CloseAsync();
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_browser != null)
        {
            await _browser.CloseAsync();
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();
        _semaphore.Dispose();
    }
}

// Internal models for axe-core results
internal class AxeResults
{
    [JsonPropertyName("violations")]
    public List<AxeViolation> Violations { get; set; } = new();

    [JsonPropertyName("passes")]
    public List<AxePass> Passes { get; set; } = new();

    [JsonPropertyName("incomplete")]
    public List<AxeIncomplete> Incomplete { get; set; } = new();
}

internal class AxeViolation
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("impact")]
    public string? Impact { get; set; }

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("help")]
    public string Help { get; set; } = string.Empty;

    [JsonPropertyName("helpUrl")]
    public string HelpUrl { get; set; } = string.Empty;

    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new();

    [JsonPropertyName("nodes")]
    public List<AxeNode> Nodes { get; set; } = new();
}

internal class AxePass
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("help")]
    public string Help { get; set; } = string.Empty;

    [JsonPropertyName("nodes")]
    public List<AxeNode> Nodes { get; set; } = new();
}

internal class AxeIncomplete
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("impact")]
    public string? Impact { get; set; }

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("help")]
    public string Help { get; set; } = string.Empty;

    [JsonPropertyName("nodes")]
    public List<AxeNode> Nodes { get; set; } = new();
}

internal class AxeNode
{
    [JsonPropertyName("html")]
    public string Html { get; set; } = string.Empty;

    [JsonPropertyName("target")]
    [JsonConverter(typeof(AxeTargetConverter))]
    public List<string> Target { get; set; } = new();

    [JsonPropertyName("failureSummary")]
    public string? FailureSummary { get; set; }
}

public class AxeTargetConverter : JsonConverter<List<string>>
{
    public override List<string> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var result = new List<string>();
        if (reader.TokenType == JsonTokenType.String)
        {
            var str = reader.GetString();
            if (!string.IsNullOrEmpty(str))
            {
                result.Add(str);
            }
            return result;
        }

        if (reader.TokenType != JsonTokenType.StartArray)
        {
            return result;
        }

        using var doc = JsonDocument.ParseValue(ref reader);
        foreach (var element in doc.RootElement.EnumerateArray())
        {
            if (element.ValueKind == JsonValueKind.String)
            {
                var val = element.GetString();
                if (!string.IsNullOrEmpty(val))
                {
                    result.Add(val);
                }
            }
            else if (element.ValueKind == JsonValueKind.Array)
            {
                var nested = element.EnumerateArray()
                    .Where(x => x.ValueKind == JsonValueKind.String)
                    .Select(x => x.GetString())
                    .Where(x => !string.IsNullOrEmpty(x));
                result.Add(string.Join(" > ", nested));
            }
        }
        return result;
    }

    public override void Write(Utf8JsonWriter writer, List<string> value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, value, options);
    }
}
