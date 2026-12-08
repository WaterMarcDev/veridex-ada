using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Scanning;
using VeridexAda.Api.Security;
using VeridexAda.Api.Services;

namespace VeridexAda.Cli;

public static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static async Task<int> Main(string[] args)
    {
        var options = CiCliOptions.Parse(args);
        if (string.IsNullOrWhiteSpace(options.Url))
        {
            Console.Error.WriteLine("Error: --url (or VERIDEX_URL) is required.");
            return 2;
        }

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(options.TimeoutSeconds));
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        try
        {
            var mode = options.ResolveEffectiveMode();
            Console.WriteLine($"VeriDex ADA Runner -> mode={mode}, url={options.Url}, standard={options.Standard}, maxPages={options.MaxPages}");

            CiScanGateResponse gateResponse = mode == "remote"
                ? await RunRemoteScanAsync(options, cts.Token)
                : await RunLocalScanAsync(options, cts.Token);

            await WriteOutputAsync(options, gateResponse);
            PrintSummary(gateResponse);

            if (!string.Equals(gateResponse.Scan.Status, "completed", StringComparison.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine($"Scan did not complete: status={gateResponse.Scan.Status}, error={gateResponse.Scan.Error}");
                return 1;
            }

            if (gateResponse.Policy is { Passed: false })
            {
                return 1;
            }

            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"VeriDex ADA Runner failed: {ex.Message}");
            return 2;
        }
    }

    private static async Task<CiScanGateResponse> RunLocalScanAsync(CiCliOptions options, CancellationToken ct)
    {
        var normalizedUrl = UrlValidator.NormalizeUrl(options.Url);
        var authConfig = options.BuildAuthConfig();
        ScanService.ValidateAuthConfig(authConfig, allowPrivateNetworks: true);

        await using var scanner = new AccessibilityScanner();
        await scanner.EnsureInitializedAsync();

        var result = await scanner.ScanUrlAsync(
            normalizedUrl,
            options.MaxPages,
            options.Standard,
            ct,
            allowPrivateNetworks: true,
            auth: authConfig);

        var scan = new ScanResponse
        {
            Id = Guid.NewGuid().ToString(),
            Status = "completed",
            Url = normalizedUrl,
            CreatedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
            Result = result,
            Summary = ScanService.BuildViolationSummary(result),
            CiMetadata = new CiMetadata
            {
                Source = options.Source,
                Repository = options.Repository,
                Branch = options.Branch,
                PrNumber = options.PrNumber,
                CommitSha = options.CommitSha
            }
        };

        // If VeriDex API coordinates are provided, ingest completed scan into VeriDex portal DB
        if (!string.IsNullOrWhiteSpace(options.ApiUrl) && !string.IsNullOrWhiteSpace(options.ApiKey))
        {
            try
            {
                using var http = CreateApiClient(options.ApiUrl, options.ApiKey);
                var ingestReq = new CiIngestRequest
                {
                    Url = normalizedUrl,
                    Standard = options.Standard,
                    MaxPages = options.MaxPages,
                    Result = result,
                    Source = options.Source,
                    Repository = options.Repository,
                    Branch = options.Branch,
                    PrNumber = options.PrNumber,
                    CommitSha = options.CommitSha,
                    MinScore = options.MinScore,
                    MaxCritical = options.MaxCritical,
                    MaxSerious = options.MaxSerious
                };

                var ingestRes = await http.PostAsJsonAsync("/api/ci/ingest", ingestReq, JsonOptions, ct);
                if (ingestRes.IsSuccessStatusCode)
                {
                    var ingested = await ingestRes.Content.ReadFromJsonAsync<CiScanGateResponse>(JsonOptions, ct);
                    if (ingested != null)
                    {
                        Console.WriteLine($"Uploaded scan to VeriDex portal: scanId={ingested.Scan.Id}");
                        return ingested;
                    }
                }
                else
                {
                    var errBody = await ingestRes.Content.ReadAsStringAsync(ct);
                    Console.Error.WriteLine($"Warning: /api/ci/ingest returned {(int)ingestRes.StatusCode}: {errBody}");
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Warning: Could not upload scan to VeriDex portal ({ex.Message}). Continuing with local gate result.");
            }
        }

        return new CiScanGateResponse
        {
            Scan = scan,
            Summary = scan.Summary,
            Policy = ScanService.EvaluatePolicy(scan, options.MinScore, options.MaxCritical, options.MaxSerious)
        };
    }

    private static async Task<CiScanGateResponse> RunRemoteScanAsync(CiCliOptions options, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(options.ApiUrl) || string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException("Remote mode requires both --api-url and --api-key.");
        }

        using var http = CreateApiClient(options.ApiUrl, options.ApiKey);
        var authConfig = options.BuildAuthConfig();
        ScanService.ValidateAuthConfig(authConfig, allowPrivateNetworks: false);

        var startRes = await http.PostAsJsonAsync("/api/ci/scans", new ScanRequest
        {
            Url = options.Url,
            MaxPages = options.MaxPages,
            Standard = options.Standard,
            Source = options.Source,
            Repository = options.Repository,
            Branch = options.Branch,
            PrNumber = options.PrNumber,
            CommitSha = options.CommitSha,
            Auth = authConfig
        }, JsonOptions, ct);

        if (!startRes.IsSuccessStatusCode)
        {
            var errBody = await startRes.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"POST /api/ci/scans failed with HTTP {(int)startRes.StatusCode}: {errBody}");
        }

        var accepted = await startRes.Content.ReadFromJsonAsync<CiScanAcceptedResponse>(JsonOptions, ct)
            ?? throw new InvalidOperationException("Empty response from POST /api/ci/scans.");

        Console.WriteLine($"Queued remote scan {accepted.Id}; polling until complete...");

        var query = new List<string>();
        if (options.MinScore.HasValue) query.Add($"minScore={options.MinScore.Value}");
        if (options.MaxCritical.HasValue) query.Add($"maxCritical={options.MaxCritical.Value}");
        if (options.MaxSerious.HasValue) query.Add($"maxSerious={options.MaxSerious.Value}");
        var pollPath = $"/api/ci/scans/{accepted.Id}" + (query.Count > 0 ? "?" + string.Join("&", query) : "");

        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            var pollRes = await http.GetAsync(pollPath, ct);
            if (!pollRes.IsSuccessStatusCode)
            {
                var errBody = await pollRes.Content.ReadAsStringAsync(ct);
                throw new InvalidOperationException($"GET {pollPath} failed with HTTP {(int)pollRes.StatusCode}: {errBody}");
            }

            var gate = await pollRes.Content.ReadFromJsonAsync<CiScanGateResponse>(JsonOptions, ct);
            if (gate == null) continue;

            Console.WriteLine($"  status={gate.Scan.Status}" + (gate.Scan.Progress != null ? $" ({gate.Scan.Progress.Percent}%)" : ""));
            if (gate.Scan.Status is "completed" or "failed")
            {
                return gate;
            }
        }

        throw new OperationCanceledException("Timed out waiting for remote VeriDex scan.");
    }

    private static HttpClient CreateApiClient(string apiUrl, string apiKey)
    {
        var baseUri = new Uri(apiUrl.TrimEnd('/') + "/");
        var client = new HttpClient { BaseAddress = baseUri, Timeout = TimeSpan.FromSeconds(60) };
        client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
        return client;
    }

    private static async Task WriteOutputAsync(CiCliOptions options, CiScanGateResponse gate)
    {
        var fullOutputPath = Path.GetFullPath(options.OutputPath);
        var dir = Path.GetDirectoryName(fullOutputPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(gate, JsonOptions);
        await File.WriteAllTextAsync(fullOutputPath, json);

        var githubOutput = Environment.GetEnvironmentVariable("GITHUB_OUTPUT");
        if (!string.IsNullOrWhiteSpace(githubOutput))
        {
            var passed = (gate.Policy?.Passed ?? string.Equals(gate.Scan.Status, "completed", StringComparison.OrdinalIgnoreCase)) ? "true" : "false";
            var score = gate.Scan.Result?.Score ?? 0;
            var critical = gate.Summary?.Critical ?? 0;
            var serious = gate.Summary?.Serious ?? 0;

            await File.AppendAllLinesAsync(githubOutput, new[]
            {
                $"passed={passed}",
                $"score={score}",
                $"critical={critical}",
                $"serious={serious}",
                $"scan_id={gate.Scan.Id}",
                $"result_file={fullOutputPath}"
            });
        }
    }

    private static void PrintSummary(CiScanGateResponse gate)
    {
        var score = gate.Scan.Result?.Score ?? 0;
        var summary = gate.Summary;
        Console.WriteLine($"Result: status={gate.Scan.Status}, score={score}/100, violations={summary?.TotalViolations ?? 0} (critical={summary?.Critical ?? 0}, serious={summary?.Serious ?? 0}, moderate={summary?.Moderate ?? 0}, minor={summary?.Minor ?? 0})");

        if (gate.Scan.Result?.AuthWallDetected == true)
        {
            Console.WriteLine($"Auth Wall Notice: {gate.Scan.Result.AuthWallReason}");
        }
        else if (!string.IsNullOrWhiteSpace(gate.Scan.Result?.AuthenticatedModeUsed))
        {
            Console.WriteLine($"Authenticated Mode: {gate.Scan.Result.AuthenticatedModeUsed}");
        }

        if (gate.Policy != null)
        {
            Console.WriteLine($"Policy Gate: {(gate.Policy.Passed ? "PASSED" : "FAILED")}");
            foreach (var reason in gate.Policy.FailureReasons)
            {
                Console.Error.WriteLine($"  - {reason}");
            }
        }
    }
}
