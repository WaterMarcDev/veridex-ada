using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using VeridexAda.Api.Configuration;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Services;
using VeridexAda.Api.Storage;

namespace VeridexAda.Api.Controllers;

/// <summary>
/// CI/CD endpoints for managing long-lived rotatable API keys and gating GitHub Actions / CI pipelines.
/// </summary>
[ApiController]
[Route("api/ci")]
public class CiController : ControllerBase
{
    private readonly CiKeyService _ciKeyService;
    private readonly ScanService _scanService;
    private readonly VeridexConfiguration _config;
    private readonly IConfiguration _configuration;
    private readonly ILogger<CiController> _logger;

    public CiController(
        CiKeyService ciKeyService,
        ScanService scanService,
        VeridexConfiguration config,
        IConfiguration configuration,
        ILogger<CiController> logger)
    {
        _ciKeyService = ciKeyService;
        _scanService = scanService;
        _config = config;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// List issued CI/CD API keys (metadata and prefixes only; plaintext keys are never stored).
    /// Requires the X-Admin-Secret header.
    /// </summary>
    [HttpGet("keys")]
    [ProducesResponseType(typeof(List<CiKeySummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> ListKeys()
    {
        var adminError = VerifyAdminSecret();
        if (adminError != null)
        {
            return adminError;
        }

        var keys = await _ciKeyService.ListKeysAsync();
        return Ok(keys);
    }

    /// <summary>
    /// Generate a new long-lived CI/CD API key (vk_ci_...). Plaintext key is returned once.
    /// Requires the X-Admin-Secret header.
    /// </summary>
    [HttpPost("keys")]
    [ProducesResponseType(typeof(CreateCiKeyResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> CreateKey([FromBody] CreateCiKeyRequest request)
    {
        var adminError = VerifyAdminSecret();
        if (adminError != null)
        {
            return adminError;
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new ErrorResponse { Error = "Key name is required." });
        }

        var created = await _ciKeyService.CreateKeyAsync(request.Name, request.CreatedBy);
        return Created($"/api/ci/keys/{created.Key.Id}", created);
    }

    /// <summary>
    /// Immediately expire/revoke an existing CI key and issue a replacement key with the same label.
    /// Requires the X-Admin-Secret header.
    /// </summary>
    [HttpPost("keys/{id}/rotate")]
    [ProducesResponseType(typeof(CreateCiKeyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> RotateKey(string id, [FromQuery] string? rotatedBy = null)
    {
        var adminError = VerifyAdminSecret();
        if (adminError != null)
        {
            return adminError;
        }

        var rotated = await _ciKeyService.RotateKeyAsync(id, rotatedBy);
        if (rotated == null)
        {
            return NotFound(new ErrorResponse { Error = "CI API key not found." });
        }

        return Ok(rotated);
    }

    /// <summary>
    /// Immediately revoke a CI API key so all subsequent pipeline calls using it fail with 401.
    /// Requires the X-Admin-Secret header.
    /// </summary>
    [HttpDelete("keys/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> RevokeKey(string id)
    {
        var adminError = VerifyAdminSecret();
        if (adminError != null)
        {
            return adminError;
        }

        var revoked = await _ciKeyService.RevokeKeyAsync(id);
        if (!revoked)
        {
            return NotFound(new ErrorResponse { Error = "CI API key not found." });
        }

        return NoContent();
    }

    /// <summary>
    /// Start an accessibility scan from CI/CD using a valid X-Api-Key header.
    /// </summary>
    [HttpPost("scans")]
    [ProducesResponseType(typeof(CiScanAcceptedResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateCiScan([FromBody] ScanRequest request, CancellationToken cancellationToken)
    {
        var key = await ValidateCiKeyAsync();
        if (key == null)
        {
            return Unauthorized(new ErrorResponse { Error = "Missing, invalid, or revoked X-Api-Key." });
        }

        if (string.IsNullOrWhiteSpace(request.Url))
        {
            return BadRequest(new ErrorResponse { Error = "URL is required." });
        }

        try
        {
            var metadata = new CiMetadata
            {
                Source = string.IsNullOrWhiteSpace(request.Source) ? "ci" : request.Source,
                Repository = request.Repository,
                Branch = request.Branch,
                PrNumber = request.PrNumber,
                CommitSha = request.CommitSha,
                CiKeyId = key.Id,
                CiKeyName = key.Name
            };

            var scan = await _scanService.CreateScanAsync(
                request.Url,
                request.MaxPages,
                request.Standard,
                $"ci_key:{key.Id}",
                null,
                cancellationToken,
                metadata,
                request.Auth);

            var response = new CiScanAcceptedResponse
            {
                Id = scan.Id,
                Status = scan.Status,
                Url = scan.Url,
                CreatedAt = scan.CreatedAt,
                PollUrl = $"/api/ci/scans/{scan.Id}",
                CiMetadata = scan.CiMetadata
            };

            return Accepted(response.PollUrl, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CI scan creation failed for {Url}", request.Url);
            return BadRequest(new ErrorResponse { Error = ex.Message });
        }
    }

    /// <summary>
    /// Poll a CI scan and optionally evaluate pass/fail thresholds (minScore, maxCritical, maxSerious).
    /// Requires a valid X-Api-Key header.
    /// </summary>
    [HttpGet("scans/{id}")]
    [ProducesResponseType(typeof(CiScanGateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCiScan(
        string id,
        [FromQuery] int? minScore = null,
        [FromQuery] int? maxCritical = null,
        [FromQuery] int? maxSerious = null)
    {
        var key = await ValidateCiKeyAsync();
        if (key == null)
        {
            return Unauthorized(new ErrorResponse { Error = "Missing, invalid, or revoked X-Api-Key." });
        }

        var scan = await _scanService.GetScanAsync(id);
        if (scan == null)
        {
            return NotFound(new ErrorResponse { Error = "Scan not found." });
        }

        return Ok(new CiScanGateResponse
        {
            Scan = scan,
            Summary = scan.Summary,
            Policy = ScanService.EvaluatePolicy(scan, minScore, maxCritical, maxSerious)
        });
    }

    /// <summary>
    /// Ingest a completed accessibility scan executed locally inside a CI runner (e.g., http://localhost builds)
    /// and evaluate pass/fail thresholds. Requires a valid X-Api-Key header.
    /// </summary>
    [HttpPost("ingest")]
    [ProducesResponseType(typeof(CiScanGateResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> IngestCiScan([FromBody] CiIngestRequest request)
    {
        var key = await ValidateCiKeyAsync();
        if (key == null)
        {
            return Unauthorized(new ErrorResponse { Error = "Missing, invalid, or revoked X-Api-Key." });
        }

        if (string.IsNullOrWhiteSpace(request.Url))
        {
            return BadRequest(new ErrorResponse { Error = "URL is required." });
        }

        try
        {
            var scan = await _scanService.IngestCiScanAsync(request, key);
            var gateResponse = new CiScanGateResponse
            {
                Scan = scan,
                Summary = scan.Summary,
                Policy = ScanService.EvaluatePolicy(scan, request.MinScore, request.MaxCritical, request.MaxSerious)
            };

            return Created($"/api/ci/scans/{scan.Id}", gateResponse);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CI scan ingestion failed for {Url}", request.Url);
            return BadRequest(new ErrorResponse { Error = ex.Message });
        }
    }

    private async Task<CiKeyEntity?> ValidateCiKeyAsync()
    {
        if (Request?.Headers.TryGetValue("X-Api-Key", out var headerVal) != true)
        {
            return null;
        }

        return await _ciKeyService.ValidateKeyAsync(headerVal.ToString());
    }

    private IActionResult? VerifyAdminSecret()
    {
        // Signed-in Admin JWT users can also manage CI keys cleanly alongside X-Admin-Secret scripts.
        if (User?.Identity?.IsAuthenticated == true && User.IsInRole("admin"))
        {
            return null;
        }

        var candidates = new[]
        {
            _configuration["CI_ADMIN_SECRET"],
            _configuration["Veridex:CiCd:AdminSecret"],
            _config.CiCd.AdminSecret
        };
        var configured = candidates.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();
        if (string.IsNullOrWhiteSpace(configured))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ErrorResponse
            {
                Error = "CI admin secret is not configured. Set CI_ADMIN_SECRET (or Veridex:CiCd:AdminSecret)."
            });
        }

        if (Request?.Headers.TryGetValue("X-Admin-Secret", out var providedValues) != true)
        {
            return Unauthorized(new ErrorResponse { Error = "Missing X-Admin-Secret header." });
        }

        var provided = providedValues.ToString();
        var expectedBytes = Encoding.UTF8.GetBytes(configured);
        var actualBytes = Encoding.UTF8.GetBytes(provided);

        if (expectedBytes.Length != actualBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
        {
            return Unauthorized(new ErrorResponse { Error = "Invalid X-Admin-Secret header." });
        }

        return null;
    }
}
