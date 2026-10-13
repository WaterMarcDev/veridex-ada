using Microsoft.AspNetCore.Mvc;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Services;

namespace VeridexAda.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ScansController : ControllerBase
{
    private readonly ScanService _scanService;
    private readonly ILogger<ScansController> _logger;

    public ScansController(ScanService scanService, ILogger<ScansController> logger)
    {
        _scanService = scanService;
        _logger = logger;
    }

    /// <summary>
    /// Create a new accessibility scan
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ScanResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateScan([FromBody] ScanRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Url))
        {
            return BadRequest(new ErrorResponse { Error = "URL is required" });
        }

        try
        {
            var response = await _scanService.CreateScanAsync(request.Url, cancellationToken);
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
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetScan(string id)
    {
        var scan = await _scanService.GetScanAsync(id);
        
        if (scan == null)
        {
            return NotFound();
        }

        return Ok(scan);
    }

    /// <summary>
    /// Get all scans
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<ScanResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllScans([FromQuery] int limit = 100)
    {
        if (limit < 1 || limit > 1000)
        {
            return BadRequest(new ErrorResponse { Error = "Limit must be between 1 and 1000" });
        }

        var scans = await _scanService.GetAllScansAsync(limit);
        return Ok(scans);
    }

    /// <summary>
    /// Delete a scan by ID
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteScan(string id)
    {
        var deleted = await _scanService.DeleteScanAsync(id);
        
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    /// <summary>
    /// Delete all scans
    /// </summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAllScans()
    {
        await _scanService.DeleteAllScansAsync();
        return NoContent();
    }
}
