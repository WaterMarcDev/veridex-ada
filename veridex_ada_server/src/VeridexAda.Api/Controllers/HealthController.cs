using Microsoft.AspNetCore.Mvc;
using VeridexAda.Api.Storage;

namespace VeridexAda.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly IScanRepository? _repository;

    public HealthController(IScanRepository? repository = null)
    {
        _repository = repository;
    }

    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetHealth()
    {
        var storage = _repository is MongoScanRepository ? "mongodb" : "file";
        return Ok(new
        {
            Status = "healthy",
            Timestamp = DateTime.UtcNow,
            Version = "1.0.0",
            Storage = storage
        });
    }
}
