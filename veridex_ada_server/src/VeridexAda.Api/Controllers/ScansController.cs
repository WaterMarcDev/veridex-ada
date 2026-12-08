using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Reporting;
using VeridexAda.Api.Security;
using VeridexAda.Api.Services;
using VeridexAda.Api.Storage;

namespace VeridexAda.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ScansController : ControllerBase
{
    private readonly ScanService _scanService;
    private readonly PdfReportGenerator _pdfReportGenerator;
    private readonly ILogger<ScansController> _logger;

    public ScansController(
        ScanService scanService,
        PdfReportGenerator pdfReportGenerator,
        ILogger<ScansController> logger)
    {
        _scanService = scanService;
        _pdfReportGenerator = pdfReportGenerator;
        _logger = logger;
    }

    private string? CurrentUserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);
    private string? CurrentUserEmail => User?.FindFirstValue(ClaimTypes.Email);
    private string? CurrentCiKeyId => User?.FindFirstValue(CiApiKeyAuthenticationDefaults.CiKeyIdClaim);
    private string? CurrentCiKeyName => User?.FindFirstValue(CiApiKeyAuthenticationDefaults.CiKeyNameClaim);
    private bool IsAdmin => User?.IsInRole("admin") == true;

    private bool CanAccessScan(ScanEntity scan)
    {
        if (User?.Identity?.IsAuthenticated != true)
        {
            return HttpContext == null;
        }
        if (IsAdmin)
        {
            return true;
        }
        if (!string.IsNullOrWhiteSpace(CurrentCiKeyId))
        {
            return scan.UserId == $"ci_key:{CurrentCiKeyId}" || scan.CiMetadata?.CiKeyId == CurrentCiKeyId;
        }
        return scan.UserId == CurrentUserId;
    }

    /// <summary>
    /// Create a new accessibility scan
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ScanResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateScan([FromBody] ScanRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Url))
        {
            return BadRequest(new ErrorResponse { Error = "URL is required" });
        }

        try
        {
            var ciMetadata = BuildCiMetadata(request, CurrentCiKeyId, CurrentCiKeyName);
            var response = await _scanService.CreateScanAsync(
                request.Url,
                request.MaxPages,
                request.Standard,
                CurrentUserId,
                CurrentUserEmail,
                cancellationToken,
                ciMetadata,
                request.Auth);
            return AcceptedAtAction(nameof(GetScan), new { id = response.Id }, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating scan for URL: {Url}", request.Url);
            return BadRequest(new ErrorResponse { Error = ex.Message });
        }
    }

    /// <summary>
    /// Get a scan by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ScanResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetScan(string id)
    {
        var entity = await _scanService.GetScanEntityAsync(id);
        if (entity == null)
        {
            return NotFound();
        }

        if (!CanAccessScan(entity))
        {
            return Forbid();
        }

        return Ok(_scanService.MapToResponse(entity));
    }

    private static CiMetadata? BuildCiMetadata(ScanRequest request, string? ciKeyId, string? ciKeyName)
    {
        if (string.IsNullOrWhiteSpace(ciKeyId) &&
            string.IsNullOrWhiteSpace(request.Source) &&
            string.IsNullOrWhiteSpace(request.Repository) &&
            string.IsNullOrWhiteSpace(request.Branch) &&
            !request.PrNumber.HasValue &&
            string.IsNullOrWhiteSpace(request.CommitSha))
        {
            return null;
        }

        return new CiMetadata
        {
            Source = string.IsNullOrWhiteSpace(request.Source) ? (!string.IsNullOrWhiteSpace(ciKeyId) ? "ci" : null) : request.Source,
            Repository = request.Repository,
            Branch = request.Branch,
            PrNumber = request.PrNumber,
            CommitSha = request.CommitSha,
            CiKeyId = ciKeyId,
            CiKeyName = ciKeyName
        };
    }

    /// <summary>
    /// Generate and download a comprehensive ADA Audit PDF Report
    /// </summary>
    [HttpGet("{id}/report.pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetScanPdfReport(string id, CancellationToken cancellationToken)
    {
        var scan = await _scanService.GetScanEntityAsync(id);
        if (scan == null)
        {
            return NotFound(new ErrorResponse { Error = "Scan not found" });
        }

        if (!CanAccessScan(scan))
        {
            return Forbid();
        }

        if (scan.Status != "completed" || scan.Result == null)
        {
            return BadRequest(new ErrorResponse { Error = $"Report cannot be generated while scan is in '{scan.Status}' state" });
        }

        try
        {
            var pdfBytes = await _pdfReportGenerator.GenerateReportPdfAsync(scan, cancellationToken);

            string host = "site";
            if (Uri.TryCreate(scan.Url, UriKind.Absolute, out var uri))
            {
                host = uri.Host.Replace(".", "-");
            }

            var safeId = scan.Id.Length >= 8 ? scan.Id[..8] : scan.Id;
            var fileName = $"veridex-ada-report-{host}-{safeId}.pdf";

            if (Response != null) Response.ContentLength = pdfBytes.Length;
            return File(pdfBytes, "application/pdf", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating PDF report for scan {ScanId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new ErrorResponse { Error = "Failed to render PDF report" });
        }
    }

    /// <summary>
    /// Generate and download a structured CSV report of scan violations
    /// </summary>
    [HttpGet("{id}/report.csv")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetScanCsvReport(string id)
    {
        var scan = await _scanService.GetScanEntityAsync(id);
        if (scan == null)
        {
            return NotFound(new ErrorResponse { Error = "Scan not found" });
        }

        if (!CanAccessScan(scan))
        {
            return Forbid();
        }

        if (scan.Status != "completed" || scan.Result == null)
        {
            return BadRequest(new ErrorResponse { Error = $"Report cannot be generated while scan is in '{scan.Status}' state" });
        }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Violation ID,Impact,Standard Tags,Description,Help,Help URL,Page Target,Failure Summary");

        foreach (var v in scan.Result.Violations)
        {
            var tags = string.Join(";", v.Tags);
            if (v.Nodes.Count > 0)
            {
                foreach (var node in v.Nodes)
                {
                    sb.AppendLine(string.Join(",",
                        EscapeCsv(v.Id),
                        EscapeCsv(v.Impact),
                        EscapeCsv(tags),
                        EscapeCsv(v.Description),
                        EscapeCsv(v.Help),
                        EscapeCsv(v.HelpUrl),
                        EscapeCsv(node.Target),
                        EscapeCsv(node.FailureSummary)
                    ));
                }
            }
            else
            {
                sb.AppendLine(string.Join(",",
                    EscapeCsv(v.Id),
                    EscapeCsv(v.Impact),
                    EscapeCsv(tags),
                    EscapeCsv(v.Description),
                    EscapeCsv(v.Help),
                    EscapeCsv(v.HelpUrl),
                    "\"\"",
                    "\"\""
                ));
            }
        }

        string host = "site";
        if (Uri.TryCreate(scan.Url, UriKind.Absolute, out var uri))
        {
            host = uri.Host.Replace(".", "-");
        }
        var safeId = scan.Id.Length >= 8 ? scan.Id[..8] : scan.Id;
        var fileName = $"veridex-ada-report-{host}-{safeId}.csv";
        var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());

        if (Response != null) Response.ContentLength = bytes.Length;
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    private static string EscapeCsv(string? field)
    {
        if (string.IsNullOrEmpty(field)) return "\"\"";
        var escaped = field.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ");
        return $"\"{escaped}\"";
    }

    /// <summary>
    /// Get scans owned by the authenticated user
    /// </summary>
    [HttpGet]
    [ApiExplorerSettings(IgnoreApi = true)]
    [ProducesResponseType(typeof(List<ScanResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllScans([FromQuery] int limit = 100)
    {
        if (limit < 1 || limit > 1000)
        {
            return BadRequest(new ErrorResponse { Error = "Limit must be between 1 and 1000" });
        }

        var scans = !string.IsNullOrWhiteSpace(CurrentUserId)
            ? await _scanService.GetUserScansAsync(CurrentUserId, limit)
            : await _scanService.GetAllScansAsync(limit);
        return Ok(scans);
    }

    /// <summary>
    /// Delete a scan by ID
    /// </summary>
    [HttpDelete("{id}")]
    [ApiExplorerSettings(IgnoreApi = true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteScan(string id)
    {
        var entity = await _scanService.GetScanEntityAsync(id);
        if (entity == null)
        {
            return NotFound();
        }

        if (!CanAccessScan(entity))
        {
            return Forbid();
        }

        var deleted = await _scanService.DeleteScanAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    /// <summary>
    /// Delete all scans owned by the authenticated user
    /// </summary>
    [HttpDelete]
    [ApiExplorerSettings(IgnoreApi = true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAllScans()
    {
        if (!string.IsNullOrWhiteSpace(CurrentUserId))
        {
            await _scanService.DeleteUserScansAsync(CurrentUserId);
        }
        else
        {
            await _scanService.DeleteAllScansAsync();
        }
        return NoContent();
    }
}
