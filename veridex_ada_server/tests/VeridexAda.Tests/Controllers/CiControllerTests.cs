using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using VeridexAda.Api.Contracts;

namespace VeridexAda.Tests.Controllers;

public class CiControllerTests : IDisposable
{
    private const string AdminSecret = "test-ci-admin-secret-value";
    private readonly string _tempDataDir;
    private readonly WebApplicationFactory<Program> _factory;

    public CiControllerTests()
    {
        _tempDataDir = Path.Combine(Path.GetTempPath(), $"veridex_ci_tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDataDir);

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Veridex:DataDirectory"] = _tempDataDir,
                    ["Veridex:MongoDb:ConnectionString"] = "",
                    ["MONGODB_URI"] = "",
                    ["Veridex:CiCd:AdminSecret"] = AdminSecret,
                    ["CI_ADMIN_SECRET"] = AdminSecret,
                    ["Veridex:CiCd:ExposeOpenApi"] = "true"
                });
            });
        });
    }

    public void Dispose()
    {
        _factory.Dispose();
        if (Directory.Exists(_tempDataDir))
        {
            Directory.Delete(_tempDataDir, recursive: true);
        }
    }

    [Fact]
    public async Task KeyManagement_ShouldRequireValidAdminSecret()
    {
        using var client = _factory.CreateClient();

        var unauthList = await client.GetAsync("/api/ci/keys");
        var unauthBody = await unauthList.Content.ReadAsStringAsync();
        unauthList.StatusCode.Should().Be(HttpStatusCode.Unauthorized, $"body was: {unauthBody}");

        var wrongSecretReq = new HttpRequestMessage(HttpMethod.Post, "/api/ci/keys")
        {
            Content = JsonContent.Create(new CreateCiKeyRequest { Name = "test-repo" })
        };
        wrongSecretReq.Headers.Add("X-Admin-Secret", "wrong-secret");
        var wrongSecretRes = await client.SendAsync(wrongSecretReq);
        wrongSecretRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateRotateAndRevokeKey_ShouldImmediatelyInvalidateOldKeys()
    {
        using var client = _factory.CreateClient();

        // 1. Create CI key
        var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/ci/keys")
        {
            Content = JsonContent.Create(new CreateCiKeyRequest
            {
                Name = "web-storefront-ci",
                CreatedBy = "devops@veridexsolutions.ai"
            })
        };
        createReq.Headers.Add("X-Admin-Secret", AdminSecret);
        var createRes = await client.SendAsync(createReq);
        createRes.StatusCode.Should().Be(HttpStatusCode.Created);

        var createdPayload = await createRes.Content.ReadFromJsonAsync<CreateCiKeyResponse>();
        createdPayload.Should().NotBeNull();
        createdPayload!.ApiKey.Should().StartWith("vk_ci_");
        createdPayload.Key.IsActive.Should().BeTrue();
        var oldKeyId = createdPayload.Key.Id;
        var oldPlaintextKey = createdPayload.ApiKey;

        // 2. Old key works for CI scan endpoints
        var ingestReq1 = BuildIngestRequest("https://staging.example.com", oldPlaintextKey, score: 92, criticalCount: 0, minScore: 85, maxCritical: 0);
        var ingestRes1 = await client.SendAsync(ingestReq1);
        ingestRes1.StatusCode.Should().Be(HttpStatusCode.Created);
        var gate1 = await ingestRes1.Content.ReadFromJsonAsync<CiScanGateResponse>();
        gate1!.Policy.Should().NotBeNull();
        gate1.Policy!.Passed.Should().BeTrue();
        gate1.Scan.CiMetadata.Should().NotBeNull();
        gate1.Scan.CiMetadata!.CiKeyName.Should().Be("web-storefront-ci");

        // 3. Rotate key -> old key MUST immediately return 401
        var rotateReq = new HttpRequestMessage(HttpMethod.Post, $"/api/ci/keys/{oldKeyId}/rotate?rotatedBy=security@veridex.ai");
        rotateReq.Headers.Add("X-Admin-Secret", AdminSecret);
        var rotateRes = await client.SendAsync(rotateReq);
        rotateRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotatedPayload = await rotateRes.Content.ReadFromJsonAsync<CreateCiKeyResponse>();
        rotatedPayload.Should().NotBeNull();
        rotatedPayload!.ApiKey.Should().StartWith("vk_ci_");
        rotatedPayload.ApiKey.Should().NotBe(oldPlaintextKey);

        var oldKeyAfterRotate = BuildIngestRequest("https://staging.example.com", oldPlaintextKey, score: 95, criticalCount: 0, minScore: 85, maxCritical: 0);
        var oldKeyCheck = await client.SendAsync(oldKeyAfterRotate);
        oldKeyCheck.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // 4. Rotated new key works cleanly
        var newKeyReq = BuildIngestRequest("https://staging.example.com", rotatedPayload.ApiKey, score: 70, criticalCount: 1, minScore: 85, maxCritical: 0);
        var newKeyRes = await client.SendAsync(newKeyReq);
        newKeyRes.StatusCode.Should().Be(HttpStatusCode.Created);

        // 5. Revoke new key -> returns 401 afterward
        var revokeReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/ci/keys/{rotatedPayload.Key.Id}");
        revokeReq.Headers.Add("X-Admin-Secret", AdminSecret);
        var revokeRes = await client.SendAsync(revokeReq);
        revokeRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var afterRevoke = BuildIngestRequest("https://staging.example.com", rotatedPayload.ApiKey, score: 99, criticalCount: 0, minScore: 85, maxCritical: 0);
        var afterRevokeRes = await client.SendAsync(afterRevoke);
        afterRevokeRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CiGateEvaluation_ShouldReportFailureReasonsAndImpactSummary()
    {
        using var client = _factory.CreateClient();
        var apiKey = await IssueTestKeyAsync(client, "gate-test");

        var ingestReq = BuildIngestRequest(
            "http://localhost:3000",
            apiKey,
            score: 72,
            criticalCount: 1,
            minScore: 85,
            maxCritical: 0);

        var ingestRes = await client.SendAsync(ingestReq);
        ingestRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await ingestRes.Content.ReadFromJsonAsync<CiScanGateResponse>();

        created.Should().NotBeNull();
        created!.Policy!.Passed.Should().BeFalse();
        created.Policy.FailureReasons.Should().HaveCount(2);
        created.Summary!.Critical.Should().Be(1);

        // Polling GET /api/ci/scans/{id} with relaxed thresholds passes
        var pollReq = new HttpRequestMessage(HttpMethod.Get, $"/api/ci/scans/{created.Scan.Id}?minScore=70&maxCritical=1");
        pollReq.Headers.Add("X-Api-Key", apiKey);
        var pollRes = await client.SendAsync(pollReq);
        pollRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var polled = await pollRes.Content.ReadFromJsonAsync<CiScanGateResponse>();
        polled!.Policy!.Passed.Should().BeTrue();
        polled.Policy.FailureReasons.Should().BeEmpty();
    }

    [Fact]
    public async Task ExistingScansEndpoint_ShouldRequireAuthAndAcceptValidApiKey()
    {
        using var client = _factory.CreateClient();

        // Unauthenticated caller without JWT or X-Api-Key gets 401
        var unauthRes = await client.PostAsJsonAsync("/api/scans", new { url = "https://example.com" });
        unauthRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Caller sending bogus X-Api-Key header is rejected with 401
        var badKeyReq = new HttpRequestMessage(HttpMethod.Post, "/api/scans")
        {
            Content = JsonContent.Create(new ScanRequest { Url = "https://example.com" })
        };
        badKeyReq.Headers.Add("X-Api-Key", "vk_ci_invalid_key_123");
        var badKeyRes = await client.SendAsync(badKeyReq);
        badKeyRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Valid X-Api-Key authenticates on /api/scans and can export CSV/PDF for its own scans
        var apiKey = await IssueTestKeyAsync(client, "scans-dual-auth");
        var validReq = new HttpRequestMessage(HttpMethod.Post, "/api/scans")
        {
            Content = JsonContent.Create(new ScanRequest { Url = "" })
        };
        validReq.Headers.Add("X-Api-Key", apiKey);
        var validRes = await client.SendAsync(validReq);
        validRes.StatusCode.Should().Be(HttpStatusCode.BadRequest); // Passed auth, hit URL validation

        var ingestReq = BuildIngestRequest("https://staging.example.com", apiKey, score: 94, criticalCount: 0, minScore: 85, maxCritical: 0);
        var ingestRes = await client.SendAsync(ingestReq);
        ingestRes.EnsureSuccessStatusCode();
        var ingested = await ingestRes.Content.ReadFromJsonAsync<CiScanGateResponse>();

        var csvReq = new HttpRequestMessage(HttpMethod.Get, $"/api/scans/{ingested!.Scan.Id}/report.csv");
        csvReq.Headers.Add("X-Api-Key", apiKey);
        var csvRes = await client.SendAsync(csvReq);
        csvRes.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OpenApiAndSwaggerEndpoints_ShouldServeSpecAndUi()
    {
        using var client = _factory.CreateClient();

        var openApiRes = await client.GetAsync("/openapi/v1.json");
        openApiRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var openApiJson = await openApiRes.Content.ReadAsStringAsync();

        using var doc = JsonDocument.Parse(openApiJson);
        var paths = doc.RootElement.GetProperty("paths");
        paths.TryGetProperty("/api/ci/scans", out _).Should().BeTrue();
        paths.TryGetProperty("/api/ci/scans/{id}", out _).Should().BeTrue();
        paths.TryGetProperty("/api/ci/ingest", out _).Should().BeTrue();
        paths.TryGetProperty("/api/ci/keys", out _).Should().BeTrue();
        paths.TryGetProperty("/api/Auth/login", out _).Should().BeTrue();
        paths.TryGetProperty("/api/Scans", out _).Should().BeTrue();
        paths.TryGetProperty("/api/Scans/{id}/report.pdf", out _).Should().BeTrue();

        // Internal portal/widget/swagger endpoints should stay hidden from Swagger
        paths.TryGetProperty("/api/Admin/overview", out _).Should().BeFalse();
        paths.TryGetProperty("/api/Widget/config", out _).Should().BeFalse();
        paths.TryGetProperty("/api/Auth/register", out _).Should().BeFalse();
        paths.TryGetProperty("/swagger", out _).Should().BeFalse();
        paths.TryGetProperty("/widget/veridex-ada.js", out _).Should().BeFalse();

        var schemes = doc.RootElement.GetProperty("components").GetProperty("securitySchemes");
        schemes.TryGetProperty("ApiKeyAuth", out _).Should().BeTrue();
        schemes.TryGetProperty("AdminSecretAuth", out _).Should().BeTrue();
        schemes.TryGetProperty("BearerAuth", out _).Should().BeTrue();

        var servers = doc.RootElement.GetProperty("servers");
        servers.GetArrayLength().Should().BeGreaterThan(0);
        servers[0].GetProperty("url").GetString().Should().Be("/");

        var swaggerRes = await client.GetAsync("/swagger/index.html");
        swaggerRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var swaggerHtml = await swaggerRes.Content.ReadAsStringAsync();
        swaggerHtml.Should().Contain("/openapi/v1.json");

        // Proxied /api/swagger and /api/openapi/v1.json routes for Nginx SPA deployments
        var apiOpenApiRes = await client.GetAsync("/api/openapi/v1.json");
        apiOpenApiRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var apiSwaggerRes = await client.GetAsync("/api/swagger/index.html");
        apiSwaggerRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var apiSwaggerHtml = await apiSwaggerRes.Content.ReadAsStringAsync();
        apiSwaggerHtml.Should().Contain("/api/openapi/v1.json");
    }

    private static async Task<string> IssueTestKeyAsync(HttpClient client, string name)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/ci/keys")
        {
            Content = JsonContent.Create(new CreateCiKeyRequest { Name = name })
        };
        req.Headers.Add("X-Admin-Secret", AdminSecret);
        var res = await client.SendAsync(req);
        res.EnsureSuccessStatusCode();
        var payload = await res.Content.ReadFromJsonAsync<CreateCiKeyResponse>();
        return payload!.ApiKey;
    }

    private static HttpRequestMessage BuildIngestRequest(
        string url,
        string apiKey,
        int score,
        int criticalCount,
        int? minScore,
        int? maxCritical)
    {
        var violations = new List<Violation>();
        for (var i = 0; i < criticalCount; i++)
        {
            violations.Add(new Violation
            {
                Id = $"critical-rule-{i}",
                Impact = "critical",
                Description = "Critical accessibility barrier",
                Help = "Fix element",
                HelpUrl = "https://dequeuniversity.com/rules/axe/4.10/image-alt",
                Tags = new List<string> { "wcag2a" },
                Nodes = new List<ViolationNode>
                {
                    new()
                    {
                        Html = "<img src=\"hero.png\">",
                        Target = "img.hero",
                        FailureSummary = "Element does not have an alt attribute"
                    }
                }
            });
        }

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/ci/ingest")
        {
            Content = JsonContent.Create(new CiIngestRequest
            {
                Url = url,
                Standard = "wcag21aa",
                MaxPages = 1,
                Source = "ci",
                Repository = "WaterMarc-Tech/sample-site",
                Branch = "feature/header",
                PrNumber = 42,
                CommitSha = "abc1234",
                MinScore = minScore,
                MaxCritical = maxCritical,
                Result = new ScanResult
                {
                    Score = score,
                    ScoringVersion = "1.0",
                    Standard = "wcag21aa",
                    ViolationCount = violations.Count,
                    PassCount = 30,
                    IncompleteCount = 0,
                    Violations = violations,
                    Passes = new List<Pass>(),
                    Incomplete = new List<Incomplete>(),
                    Metadata = new PageMetadata
                    {
                        Title = "Sample Site",
                        Url = url,
                        ScannedAt = DateTime.UtcNow
                    },
                    ScanDurationSeconds = 1.4
                }
            })
        };
        request.Headers.Add("X-Api-Key", apiKey);
        return request;
    }

    [Fact]
    public async Task CreateCiScan_WithIncompleteFormAuth_ShouldReturnBadRequest()
    {
        using var client = _factory.CreateClient();
        var apiKey = await IssueTestKeyAsync(client, "auth-validation-repo");

        var req = new HttpRequestMessage(HttpMethod.Post, "/api/ci/scans")
        {
            Content = JsonContent.Create(new ScanRequest
            {
                Url = "https://example.com",
                MaxPages = 3,
                Standard = "wcag21aa",
                Auth = new ScanAuthConfig
                {
                    Type = "form",
                    Username = "qa@example.com"
                    // Intentionally missing Password
                }
            })
        };
        req.Headers.Add("X-Api-Key", apiKey);

        var res = await client.SendAsync(req);
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task IngestScan_ShouldPreserveAuthWallDiagnostics()
    {
        using var client = _factory.CreateClient();
        var apiKey = await IssueTestKeyAsync(client, "auth-wall-ingest-repo");

        var req = new HttpRequestMessage(HttpMethod.Post, "/api/ci/ingest")
        {
            Content = JsonContent.Create(new CiIngestRequest
            {
                Url = "https://app.example.com/dashboard",
                Standard = "wcag21aa",
                MaxPages = 5,
                Result = new ScanResult
                {
                    Score = 95,
                    ScoringVersion = "1.0",
                    Standard = "wcag21aa",
                    ViolationCount = 0,
                    PassCount = 12,
                    IncompleteCount = 0,
                    AuthWallDetected = true,
                    AuthWallReason = "3 route(s) redirected to the login page.",
                    RedirectedToLoginCount = 3,
                    SkippedDuplicatePagesCount = 2,
                    Violations = new List<Violation>(),
                    Passes = new List<Pass>(),
                    Incomplete = new List<Incomplete>(),
                    Metadata = new PageMetadata { Title = "Sign In", Url = "https://app.example.com/login", ScannedAt = DateTime.UtcNow },
                    ScanDurationSeconds = 1.1
                }
            })
        };
        req.Headers.Add("X-Api-Key", apiKey);

        var res = await client.SendAsync(req);
        res.StatusCode.Should().Be(HttpStatusCode.Created);

        var payload = await res.Content.ReadFromJsonAsync<CiScanGateResponse>();
        payload!.Scan.Result!.AuthWallDetected.Should().BeTrue();
        payload.Scan.Result.AuthWallReason.Should().Contain("redirected to the login page");
        payload.Scan.Result.RedirectedToLoginCount.Should().Be(3);
        payload.Scan.Result.SkippedDuplicatePagesCount.Should().Be(2);
    }
}
