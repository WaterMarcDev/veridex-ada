using System.Collections.Concurrent;

namespace VeridexAda.Api.Storage;

public class InMemoryWidgetRepository : IWidgetRepository
{
    private readonly ConcurrentDictionary<string, WidgetSiteEntity> _sites = new();
    private readonly ConcurrentDictionary<string, BlockedDomainEntity> _blocked = new();
    private readonly ConcurrentDictionary<string, WidgetDailyMetricEntity> _daily = new();

    private static string BuildSiteId(string siteKey, string hostname) =>
        $"{siteKey}::{MongoWidgetRepository.NormalizeHostname(hostname)}";

    public Task<WidgetSiteEntity?> GetSiteAsync(string siteKey, string hostname)
    {
        _sites.TryGetValue(BuildSiteId(siteKey, hostname), out var site);
        return Task.FromResult(site);
    }

    public Task<List<WidgetSiteEntity>> GetSitesByUserAsync(string userId)
    {
        return Task.FromResult(_sites.Values.Where(s => s.UserId == userId).OrderByDescending(s => s.LastSeenAt).ToList());
    }

    public Task<List<WidgetSiteEntity>> GetAllSitesAsync()
    {
        return Task.FromResult(_sites.Values.OrderByDescending(s => s.LastSeenAt).ToList());
    }

    public Task<List<BlockedDomainEntity>> GetBlockedDomainsAsync()
    {
        return Task.FromResult(_blocked.Values.OrderByDescending(b => b.BlockedAt).ToList());
    }

    public Task<(bool Allowed, string? Reason)> CheckAccessAsync(string? siteKey, string hostname)
    {
        var norm = MongoWidgetRepository.NormalizeHostname(hostname);
        if (string.IsNullOrEmpty(norm)) return Task.FromResult<(bool, string?)>((true, null));

        var domainMatch = _blocked.Values.FirstOrDefault(b =>
            norm == b.Domain || norm.EndsWith($".{b.Domain}", StringComparison.Ordinal));
        if (domainMatch != null)
        {
            return Task.FromResult<(bool, string?)>((false, domainMatch.Reason ?? "Blocked by administrator"));
        }

        if (!string.IsNullOrWhiteSpace(siteKey) && _sites.TryGetValue(BuildSiteId(siteKey, norm), out var site) && site.IsBlocked)
        {
            return Task.FromResult<(bool, string?)>((false, site.BlockedReason ?? "Blocked by administrator"));
        }

        return Task.FromResult<(bool, string?)>((true, null));
    }

    public Task RecordTelemetryAsync(
        string userId,
        string? userEmail,
        string siteKey,
        string hostname,
        string eventType,
        string? feature,
        string? pagePath,
        string? widgetVersion,
        string? position)
    {
        var now = DateTime.UtcNow;
        var norm = MongoWidgetRepository.NormalizeHostname(hostname);
        var siteId = BuildSiteId(siteKey, norm);

        var site = _sites.AddOrUpdate(
            siteId,
            _ => new WidgetSiteEntity
            {
                Id = siteId,
                UserId = userId,
                UserEmail = userEmail,
                SiteKey = siteKey,
                Hostname = norm,
                FirstSeenAt = now,
                LastSeenAt = now,
                TotalLoads = eventType == "load" ? 1 : 0,
                PanelOpens = eventType == "panel_open" ? 1 : 0,
                LastWidgetVersion = widgetVersion,
                LastPosition = position,
                LastPagePath = pagePath,
            },
            (_, existing) =>
            {
                existing.LastSeenAt = now;
                existing.UserEmail = userEmail;
                if (eventType == "load") existing.TotalLoads++;
                if (eventType == "panel_open") existing.PanelOpens++;
                if (!string.IsNullOrWhiteSpace(widgetVersion)) existing.LastWidgetVersion = widgetVersion;
                if (!string.IsNullOrWhiteSpace(position)) existing.LastPosition = position;
                if (!string.IsNullOrWhiteSpace(pagePath)) existing.LastPagePath = pagePath;
                return existing;
            });

        var dateKey = now.ToString("yyyy-MM-dd");
        var dailyId = $"{siteId}::{dateKey}";
        _daily.AddOrUpdate(
            dailyId,
            _ =>
            {
                var d = new WidgetDailyMetricEntity
                {
                    Id = dailyId,
                    UserId = userId,
                    SiteKey = siteKey,
                    Hostname = norm,
                    Date = dateKey,
                    Loads = eventType == "load" ? 1 : 0,
                    PanelOpens = eventType == "panel_open" ? 1 : 0,
                };
                if (!string.IsNullOrWhiteSpace(feature)) d.FeatureUsage[feature] = 1;
                return d;
            },
            (_, existing) =>
            {
                if (eventType == "load") existing.Loads++;
                if (eventType == "panel_open") existing.PanelOpens++;
                if (!string.IsNullOrWhiteSpace(feature))
                {
                    existing.FeatureUsage[feature] = existing.FeatureUsage.GetValueOrDefault(feature) + 1;
                }
                return existing;
            });

        return Task.CompletedTask;
    }

    public Task<Dictionary<string, long>> GetFeatureTotalsForUserAsync(string userId)
    {
        var totals = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in _daily.Values.Where(x => x.UserId == userId))
        {
            foreach (var kv in d.FeatureUsage)
                totals[kv.Key] = totals.GetValueOrDefault(kv.Key) + kv.Value;
        }
        return Task.FromResult(totals);
    }

    public Task<Dictionary<string, long>> GetGlobalFeatureTotalsAsync()
    {
        var totals = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in _daily.Values)
        {
            foreach (var kv in d.FeatureUsage)
                totals[kv.Key] = totals.GetValueOrDefault(kv.Key) + kv.Value;
        }
        return Task.FromResult(totals);
    }

    public Task BlockSiteAsync(string siteKey, string hostname, string adminId, string? reason)
    {
        var id = BuildSiteId(siteKey, hostname);
        if (_sites.TryGetValue(id, out var site))
        {
            site.IsBlocked = true;
            site.BlockedAt = DateTime.UtcNow;
            site.BlockedByAdminId = adminId;
            site.BlockedReason = reason ?? "Blocked by administrator";
        }
        return Task.CompletedTask;
    }

    public Task UnblockSiteAsync(string siteKey, string hostname)
    {
        var id = BuildSiteId(siteKey, hostname);
        if (_sites.TryGetValue(id, out var site))
        {
            site.IsBlocked = false;
            site.BlockedAt = null;
            site.BlockedByAdminId = null;
            site.BlockedReason = null;
        }
        return Task.CompletedTask;
    }

    public Task BlockGlobalDomainAsync(string hostname, string adminId, string? reason)
    {
        var norm = MongoWidgetRepository.NormalizeHostname(hostname);
        _blocked[norm] = new BlockedDomainEntity
        {
            Id = norm,
            Domain = norm,
            BlockedAt = DateTime.UtcNow,
            BlockedByAdminId = adminId,
            Reason = reason ?? "Blocked globally by administrator"
        };
        foreach (var site in _sites.Values.Where(s => s.Hostname == norm))
        {
            site.IsBlocked = true;
            site.BlockedAt = DateTime.UtcNow;
            site.BlockedByAdminId = adminId;
            site.BlockedReason = _blocked[norm].Reason;
        }
        return Task.CompletedTask;
    }

    public Task UnblockGlobalDomainAsync(string hostname)
    {
        var norm = MongoWidgetRepository.NormalizeHostname(hostname);
        _blocked.TryRemove(norm, out _);
        foreach (var site in _sites.Values.Where(s => s.Hostname == norm))
        {
            site.IsBlocked = false;
            site.BlockedAt = null;
            site.BlockedByAdminId = null;
            site.BlockedReason = null;
        }
        return Task.CompletedTask;
    }
}
