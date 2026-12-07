using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Services;
using VeridexAda.Api.Storage;

namespace VeridexAda.Api.Controllers;

[ApiController]
[ApiExplorerSettings(IgnoreApi = true)]
[Route("api/[controller]")]
public class WidgetController : ControllerBase
{
    private readonly IWidgetRepository _widgetRepository;
    private readonly IUserRepository _userRepository;
    private readonly WidgetAccessCache _accessCache;

    public WidgetController(
        IWidgetRepository widgetRepository,
        IUserRepository userRepository,
        WidgetAccessCache accessCache)
    {
        _widgetRepository = widgetRepository;
        _userRepository = userRepository;
        _accessCache = accessCache;
    }

    [HttpGet("config")]
    [AllowAnonymous]
    [EnableCors("WidgetPublicCors")]
    [ProducesResponseType(typeof(WidgetConfigResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConfig([FromQuery] string? siteKey, [FromQuery] string? host)
    {
        var effectiveHost = ResolveEffectiveHostname(host);
        if (string.IsNullOrWhiteSpace(effectiveHost))
        {
            return Ok(new WidgetConfigResponse { Allowed = true });
        }

        if (!_accessCache.TryGet(siteKey, effectiveHost, out var decision))
        {
            decision = await _widgetRepository.CheckAccessAsync(siteKey, effectiveHost);
            _accessCache.Set(siteKey, effectiveHost, decision);
        }

        return Ok(new WidgetConfigResponse
        {
            Allowed = decision.Allowed,
            Reason = decision.Reason
        });
    }

    [HttpPost("telemetry")]
    [AllowAnonymous]
    [EnableCors("WidgetPublicCors")]
    public async Task<IActionResult> RecordTelemetry([FromBody] WidgetTelemetryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.SiteKey) || string.IsNullOrWhiteSpace(request.Event))
        {
            return BadRequest(new ErrorResponse { Error = "siteKey and event are required" });
        }

        var effectiveHost = ResolveEffectiveHostname(request.Host);
        if (string.IsNullOrWhiteSpace(effectiveHost))
        {
            return BadRequest(new ErrorResponse { Error = "Could not determine target website host" });
        }

        if (!_accessCache.TryGet(request.SiteKey, effectiveHost, out var decision))
        {
            decision = await _widgetRepository.CheckAccessAsync(request.SiteKey, effectiveHost);
            _accessCache.Set(request.SiteKey, effectiveHost, decision);
        }

        if (!decision.Allowed)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new WidgetConfigResponse
            {
                Allowed = false,
                Reason = decision.Reason
            });
        }

        var owner = await _userRepository.GetByWidgetKeyAsync(request.SiteKey.Trim());
        if (owner == null || !owner.IsActive)
        {
            return Ok(new WidgetConfigResponse { Allowed = true });
        }

        await _widgetRepository.RecordTelemetryAsync(
            userId: owner.Id,
            userEmail: owner.Email,
            siteKey: request.SiteKey.Trim(),
            hostname: effectiveHost,
            eventType: request.Event.Trim().ToLowerInvariant(),
            feature: request.Feature,
            pagePath: request.PagePath,
            widgetVersion: request.WidgetVersion,
            position: request.Position);

        return Ok(new WidgetConfigResponse { Allowed = true });
    }

    [HttpGet("my-sites")]
    [Authorize]
    [ProducesResponseType(typeof(UserWidgetSummaryResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMySites()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            return Unauthorized();
        }

        var sites = await _widgetRepository.GetSitesByUserAsync(userId);
        var featureTotals = await _widgetRepository.GetFeatureTotalsForUserAsync(userId);
        var weekAgo = DateTime.UtcNow.AddDays(-7);

        return Ok(new UserWidgetSummaryResponse
        {
            WidgetKey = user.WidgetKey,
            TotalSites = sites.Count,
            ActiveSites = sites.Count(s => !s.IsBlocked && s.LastSeenAt >= weekAgo),
            BlockedSites = sites.Count(s => s.IsBlocked),
            TotalLoads = sites.Sum(s => s.TotalLoads),
            TotalPanelOpens = sites.Sum(s => s.PanelOpens),
            Sites = sites.Select(MapSiteToDto).ToList(),
            TopFeatures = featureTotals
        });
    }

    public static WidgetSiteDto MapSiteToDto(WidgetSiteEntity s) => new()
    {
        Id = s.Id,
        UserId = s.UserId,
        UserEmail = s.UserEmail,
        SiteKey = s.SiteKey,
        Hostname = s.Hostname,
        FirstSeenAt = s.FirstSeenAt,
        LastSeenAt = s.LastSeenAt,
        TotalLoads = s.TotalLoads,
        PanelOpens = s.PanelOpens,
        LastWidgetVersion = s.LastWidgetVersion,
        LastPosition = s.LastPosition,
        LastPagePath = s.LastPagePath,
        IsBlocked = s.IsBlocked,
        BlockedReason = s.BlockedReason,
        BlockedAt = s.BlockedAt
    };

    private string ResolveEffectiveHostname(string? requestedHost)
    {
        // Browser-enforced Origin/Referer headers take precedence over query/body host
        var origin = Request?.Headers.Origin.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(origin) &&
            Uri.TryCreate(origin, UriKind.Absolute, out var originUri))
        {
            return MongoWidgetRepository.NormalizeHostname(originUri.Host);
        }

        var referer = Request?.Headers.Referer.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(referer) &&
            Uri.TryCreate(referer, UriKind.Absolute, out var refererUri))
        {
            return MongoWidgetRepository.NormalizeHostname(refererUri.Host);
        }

        return MongoWidgetRepository.NormalizeHostname(requestedHost ?? "");
    }
}
