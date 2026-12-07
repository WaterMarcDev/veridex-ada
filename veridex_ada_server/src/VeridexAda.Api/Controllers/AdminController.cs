using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Services;
using VeridexAda.Api.Storage;

namespace VeridexAda.Api.Controllers;

[ApiController]
[Authorize(Roles = "admin")]
[ApiExplorerSettings(IgnoreApi = true)]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly IUserRepository _userRepository;
    private readonly IWidgetRepository _widgetRepository;
    private readonly ScanService _scanService;
    private readonly WidgetAccessCache _accessCache;

    public AdminController(
        IUserRepository userRepository,
        IWidgetRepository widgetRepository,
        ScanService scanService,
        WidgetAccessCache accessCache)
    {
        _userRepository = userRepository;
        _widgetRepository = widgetRepository;
        _scanService = scanService;
        _accessCache = accessCache;
    }

    [HttpGet("overview")]
    [ProducesResponseType(typeof(AdminOverviewResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverview()
    {
        var users = await _userRepository.GetAllAsync();
        var scans = await _scanService.GetAllScanEntitiesAsync(1000);
        var sites = await _widgetRepository.GetAllSitesAsync();
        var topFeatures = await _widgetRepository.GetGlobalFeatureTotalsAsync();

        var completedScans = scans.Where(s => s.Status == "completed" && s.Result != null).ToList();
        var avgScore = completedScans.Count > 0
            ? (int)Math.Round(completedScans.Average(s => s.Result!.Score))
            : 0;

        var weekAgo = DateTime.UtcNow.AddDays(-7);

        return Ok(new AdminOverviewResponse
        {
            TotalUsers = users.Count,
            ActiveUsers = users.Count(u => u.IsActive),
            TotalScans = scans.Count,
            CompletedScans = completedScans.Count,
            AverageComplianceScore = avgScore,
            TotalWidgetSites = sites.Count,
            ActiveWidgetSites7d = sites.Count(s => !s.IsBlocked && s.LastSeenAt >= weekAgo),
            BlockedWidgetSites = sites.Count(s => s.IsBlocked),
            TotalWidgetLoads = sites.Sum(s => s.TotalLoads),
            TotalPanelOpens = sites.Sum(s => s.PanelOpens),
            TopFeatures = topFeatures,
            RecentScans = scans
                .OrderByDescending(s => s.CreatedAt)
                .Take(15)
                .Select(s => new AdminRecentScanDto
                {
                    Id = s.Id,
                    Url = s.Url,
                    Status = s.Status,
                    UserEmail = s.UserEmail,
                    Score = s.Result?.Score,
                    ViolationCount = s.Result?.ViolationCount,
                    CreatedAt = s.CreatedAt,
                    CiMetadata = s.CiMetadata
                })
                .ToList()
        });
    }

    [HttpGet("users")]
    [ProducesResponseType(typeof(List<AdminUserSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _userRepository.GetAllAsync();
        var scans = await _scanService.GetAllScanEntitiesAsync(1000);
        var sites = await _widgetRepository.GetAllSitesAsync();
        var weekAgo = DateTime.UtcNow.AddDays(-7);

        var scansByUser = scans
            .Where(s => !string.IsNullOrEmpty(s.UserId))
            .GroupBy(s => s.UserId!)
            .ToDictionary(g => g.Key, g => g.ToList());

        var sitesByUser = sites
            .GroupBy(s => s.UserId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var result = users.Select(u =>
        {
            var userScans = scansByUser.GetValueOrDefault(u.Id, new List<ScanEntity>());
            var completed = userScans.Where(s => s.Status == "completed" && s.Result != null).ToList();
            var avg = completed.Count > 0 ? (int)Math.Round(completed.Average(s => s.Result!.Score)) : 0;

            var userSites = sitesByUser.GetValueOrDefault(u.Id, new List<WidgetSiteEntity>());
            return new AdminUserSummaryDto
            {
                Id = u.Id,
                Name = u.Name,
                Email = u.Email,
                Role = u.Role,
                WidgetKey = u.WidgetKey,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt,
                ScanCount = userScans.Count,
                AverageScore = avg,
                WidgetSiteCount = userSites.Count,
                ActiveWidgetSiteCount = userSites.Count(s => !s.IsBlocked && s.LastSeenAt >= weekAgo),
                TotalWidgetLoads = userSites.Sum(s => s.TotalLoads),
                WidgetSites = userSites.Select(WidgetController.MapSiteToDto).ToList()
            };
        }).ToList();

        return Ok(result);
    }

    [HttpPatch("users/{id}/status")]
    public async Task<IActionResult> UpdateUserStatus(string id, [FromBody] UpdateUserStatusRequest request)
    {
        var currentAdminId = User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == currentAdminId && !request.IsActive)
        {
            return BadRequest(new ErrorResponse { Error = "Administrators cannot suspend their own account." });
        }

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return NotFound(new ErrorResponse { Error = "User not found." });
        }

        user.IsActive = request.IsActive;
        if (!request.IsActive)
        {
            user.RefreshTokens.Clear();
        }
        await _userRepository.UpdateAsync(user);

        return Ok(AuthService.MapToDto(user));
    }

    [HttpGet("widget-sites")]
    [ProducesResponseType(typeof(AdminWidgetInventoryResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWidgetSites()
    {
        var sites = await _widgetRepository.GetAllSitesAsync();
        var blocked = await _widgetRepository.GetBlockedDomainsAsync();

        return Ok(new AdminWidgetInventoryResponse
        {
            Sites = sites.Select(WidgetController.MapSiteToDto).ToList(),
            BlockedDomains = blocked.Select(b => new BlockedDomainDto
            {
                Domain = b.Domain,
                Reason = b.Reason,
                BlockedAt = b.BlockedAt
            }).ToList()
        });
    }

    [HttpPost("widget-sites/block")]
    public async Task<IActionResult> BlockWidgetSite([FromBody] AdminBlockWidgetRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Hostname))
        {
            return BadRequest(new ErrorResponse { Error = "Hostname is required." });
        }

        var adminId = User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "admin";

        if (request.GlobalBlock || string.IsNullOrWhiteSpace(request.SiteKey))
        {
            await _widgetRepository.BlockGlobalDomainAsync(request.Hostname, adminId, request.Reason);
        }
        else
        {
            await _widgetRepository.BlockSiteAsync(request.SiteKey.Trim(), request.Hostname, adminId, request.Reason);
        }

        _accessCache.InvalidateAll();
        return Ok(new { message = $"Widget access blocked on {MongoWidgetRepository.NormalizeHostname(request.Hostname)}" });
    }

    [HttpPost("widget-sites/unblock")]
    public async Task<IActionResult> UnblockWidgetSite([FromBody] AdminUnblockWidgetRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Hostname))
        {
            return BadRequest(new ErrorResponse { Error = "Hostname is required." });
        }

        if (request.GlobalUnblock || string.IsNullOrWhiteSpace(request.SiteKey))
        {
            await _widgetRepository.UnblockGlobalDomainAsync(request.Hostname);
        }
        else
        {
            await _widgetRepository.UnblockSiteAsync(request.SiteKey.Trim(), request.Hostname);
        }

        _accessCache.InvalidateAll();
        return Ok(new { message = $"Widget access restored on {MongoWidgetRepository.NormalizeHostname(request.Hostname)}" });
    }
}
