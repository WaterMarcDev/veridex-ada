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
    private readonly SemaphoreSlim _semaphore = new(3, 3); // Max 3 concurrent scans
    private bool _disposed;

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
    }

    public async Task<ScanResult> ScanUrlAsync(string url, CancellationToken cancellationToken = default)
    {
        if (_browser == null)
        {
            throw new InvalidOperationException("Scanner not initialized. Call InitializeAsync first.");
        }

        await _semaphore.WaitAsync(cancellationToken);
        
        try
        {
            var stopwatch = Stopwatch.StartNew();
            
            // Validate URL
            var validation = UrlValidator.ValidateUrl(url);
            if (!validation.IsValid)
            {
                throw new InvalidOperationException(validation.ErrorMessage);
            }

            var validatedUri = validation.ValidatedUri!;

            // Create isolated browser context
            var context = await _browser.NewContextAsync(new BrowserNewContextOptions
            {
                JavaScriptEnabled = true,
                IgnoreHTTPSErrors = false,
                UserAgent = "VeridexADA-Scanner/1.0 (Accessibility Audit Bot)"
            });

            try
            {
                var page = await context.NewPageAsync();

                // Set navigation timeout
                page.SetDefaultTimeout(30000); // 30 seconds
                page.SetDefaultNavigationTimeout(30000);

                // Navigate to the URL waiting for DOM ready
                var response = await page.GotoAsync(validatedUri.ToString(), new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.DOMContentLoaded,
                    Timeout = 30000
                });

                if (response == null)
                {
                    throw new InvalidOperationException("Failed to load page");
                }

                // Wait for the full load state (stylesheets, scripts) with a graceful fallback timeout
                try
                {
                    await page.WaitForLoadStateAsync(LoadState.Load, new PageWaitForLoadStateOptions { Timeout = 10000 });
                }
                catch (TimeoutException)
                {
                    // Proceed even if external assets or CDNs are slow
                }

                // Optionally allow network to settle for SPAs, but don't fail if continuous requests exist
                try
                {
                    await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 4000 });
                }
                catch (TimeoutException)
                {
                    // Proceed even if continuous analytics, websockets, or video streams keep the network active
                }

                // Small pause for client-side JavaScript hydration (Next.js, React, Vue)
                await Task.Delay(500, cancellationToken);

                // Validate redirect destinations
                var finalUrl = page.Url;
                if (finalUrl != validatedUri.ToString())
                {
                    var finalUri = new Uri(finalUrl);
                    var redirectValidation = UrlValidator.ValidateRedirectDestination(finalUri);
                    if (!redirectValidation.IsValid)
                    {
                        throw new InvalidOperationException($"Redirect validation failed: {redirectValidation.ErrorMessage}");
                    }
                }

                // Inject axe-core
                await InjectAxeCoreAsync(page);

                // Run axe accessibility scan
                var axeResults = await RunAxeScanAsync(page, cancellationToken);

                stopwatch.Stop();

                // Get page metadata
                var title = await page.TitleAsync();
                var metadata = new PageMetadata
                {
                    Title = title,
                    Url = page.Url,
                    ScannedAt = DateTime.UtcNow
                };

                // Transform axe results to our format
                var result = TransformAxeResults(axeResults, metadata, stopwatch.Elapsed.TotalSeconds);

                return result;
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

    private async Task InjectAxeCoreAsync(IPage page)
    {
        // Inject axe-core from CDN
        await page.AddScriptTagAsync(new PageAddScriptTagOptions
        {
            Url = "https://cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js"
        });

        // Wait for axe to be available
        await page.WaitForFunctionAsync("typeof axe !== 'undefined'");
    }

    private async Task<AxeResults> RunAxeScanAsync(IPage page, CancellationToken cancellationToken)
    {
        // Run axe scan
        var resultsJson = await page.EvaluateAsync<string>(@"
            async () => {
                const results = await axe.run({
                    resultTypes: ['violations', 'passes', 'incomplete']
                });
                return JSON.stringify(results);
            }
        ");

        var results = JsonSerializer.Deserialize<AxeResults>(resultsJson, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? throw new InvalidOperationException("Failed to parse axe results");

        return results;
    }

    private ScanResult TransformAxeResults(AxeResults axeResults, PageMetadata metadata, double scanDuration)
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
