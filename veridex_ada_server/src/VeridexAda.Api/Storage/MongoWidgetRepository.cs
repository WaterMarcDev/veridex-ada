using MongoDB.Driver;

namespace VeridexAda.Api.Storage;

public class MongoWidgetRepository : IWidgetRepository
{
    private readonly IMongoCollection<WidgetSiteEntity> _sites;
    private readonly IMongoCollection<BlockedDomainEntity> _blockedDomains;
    private readonly IMongoCollection<WidgetDailyMetricEntity> _dailyMetrics;
    private readonly ILogger<MongoWidgetRepository>? _logger;
    private int _indexesEnsured;

    static MongoWidgetRepository()
    {
        MongoSerialization.EnsureRegistered();
    }

    public MongoWidgetRepository(
        string connectionString,
        string databaseName = "ada_tool_veridex",
        ILogger<MongoWidgetRepository>? logger = null)
    {
        _logger = logger;

        var settings = MongoClientSettings.FromConnectionString(connectionString);
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(10);
        settings.ConnectTimeout = TimeSpan.FromSeconds(10);

        var db = new MongoClient(settings).GetDatabase(databaseName);
        _sites = db.GetCollection<WidgetSiteEntity>("widget_sites");
        _blockedDomains = db.GetCollection<BlockedDomainEntity>("blocked_domains");
        _dailyMetrics = db.GetCollection<WidgetDailyMetricEntity>("widget_daily_metrics");
    }

    public async Task EnsureIndexesAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _indexesEnsured, 1) == 1)
        {
            return;
        }

        try
        {
            await _sites.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<WidgetSiteEntity>(Builders<WidgetSiteEntity>.IndexKeys.Ascending(x => x.UserId)),
                new CreateIndexModel<WidgetSiteEntity>(Builders<WidgetSiteEntity>.IndexKeys.Ascending(x => x.Hostname)),
                new CreateIndexModel<WidgetSiteEntity>(Builders<WidgetSiteEntity>.IndexKeys.Descending(x => x.LastSeenAt)),
            }, cancellationToken);

            await _dailyMetrics.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<WidgetDailyMetricEntity>(Builders<WidgetDailyMetricEntity>.IndexKeys.Ascending(x => x.UserId)),
                new CreateIndexModel<WidgetDailyMetricEntity>(Builders<WidgetDailyMetricEntity>.IndexKeys.Descending(x => x.Date)),
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            Interlocked.Exchange(ref _indexesEnsured, 0);
            _logger?.LogWarning(ex, "Deferred MongoDB widget index creation.");
        }
    }

    public static string NormalizeHostname(string host)
    {
        var h = (host ?? "").Trim().ToLowerInvariant();
        if (Uri.TryCreate(h.StartsWith("http") ? h : $"https://{h}", UriKind.Absolute, out var uri))
        {
            h = uri.Host.ToLowerInvariant();
        }
        return h.TrimEnd('.');
    }

    private static string BuildSiteId(string siteKey, string hostname) => $"{siteKey}::{NormalizeHostname(hostname)}";

    private static string BuildDailyId(string siteKey, string hostname, string date) => $"{siteKey}::{NormalizeHostname(hostname)}::{date}";

    public async Task<WidgetSiteEntity?> GetSiteAsync(string siteKey, string hostname)
    {
        var id = BuildSiteId(siteKey, hostname);
        return await _sites.Find(Builders<WidgetSiteEntity>.Filter.Eq(x => x.Id, id)).FirstOrDefaultAsync();
    }

    public async Task<List<WidgetSiteEntity>> GetSitesByUserAsync(string userId)
    {
        return await _sites
            .Find(Builders<WidgetSiteEntity>.Filter.Eq(x => x.UserId, userId))
            .SortByDescending(x => x.LastSeenAt)
            .ToListAsync();
    }

    public async Task<List<WidgetSiteEntity>> GetAllSitesAsync()
    {
        return await _sites
            .Find(Builders<WidgetSiteEntity>.Filter.Empty)
            .SortByDescending(x => x.LastSeenAt)
            .ToListAsync();
    }

    public async Task<List<BlockedDomainEntity>> GetBlockedDomainsAsync()
    {
        return await _blockedDomains
            .Find(Builders<BlockedDomainEntity>.Filter.Empty)
            .SortByDescending(x => x.BlockedAt)
            .ToListAsync();
    }

    public async Task<(bool Allowed, string? Reason)> CheckAccessAsync(string? siteKey, string hostname)
    {
        var normalizedHost = NormalizeHostname(hostname);
        if (string.IsNullOrEmpty(normalizedHost))
        {
            return (true, null);
        }

        // 1. Check global domain blocklist (exact match or parent wildcard match)
        var allBlocked = await _blockedDomains.Find(Builders<BlockedDomainEntity>.Filter.Empty).ToListAsync();
        var domainMatch = allBlocked.FirstOrDefault(b =>
            normalizedHost == b.Domain || normalizedHost.EndsWith($".{b.Domain}", StringComparison.Ordinal));
        if (domainMatch != null)
        {
            return (false, domainMatch.Reason ?? $"Widget disabled for domain '{normalizedHost}' by administrator.");
        }

        // 2. Check specific siteKey + hostname block
        if (!string.IsNullOrWhiteSpace(siteKey))
        {
            var site = await GetSiteAsync(siteKey, normalizedHost);
            if (site != null && site.IsBlocked)
            {
                return (false, site.BlockedReason ?? $"Widget disabled on '{normalizedHost}' by administrator.");
            }
        }

        return (true, null);
    }

    public async Task RecordTelemetryAsync(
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
        await EnsureIndexesAsync();

        var now = DateTime.UtcNow;
        var normHost = NormalizeHostname(hostname);
        var siteId = BuildSiteId(siteKey, normHost);
        var dateKey = now.ToString("yyyy-MM-dd");
        var dailyId = BuildDailyId(siteKey, normHost, dateKey);

        var isLoad = string.Equals(eventType, "load", StringComparison.OrdinalIgnoreCase);
        var isPanelOpen = string.Equals(eventType, "panel_open", StringComparison.OrdinalIgnoreCase);

        var siteUpdate = Builders<WidgetSiteEntity>.Update
            .SetOnInsert(x => x.Id, siteId)
            .SetOnInsert(x => x.UserId, userId)
            .SetOnInsert(x => x.SiteKey, siteKey)
            .SetOnInsert(x => x.Hostname, normHost)
            .SetOnInsert(x => x.FirstSeenAt, now)
            .SetOnInsert(x => x.IsBlocked, false)
            .Set(x => x.LastSeenAt, now)
            .Set(x => x.UserEmail, userEmail)
            .Inc(x => x.TotalLoads, isLoad ? 1L : 0L)
            .Inc(x => x.PanelOpens, isPanelOpen ? 1L : 0L);

        if (!string.IsNullOrWhiteSpace(widgetVersion))
            siteUpdate = siteUpdate.Set(x => x.LastWidgetVersion, widgetVersion);
        if (!string.IsNullOrWhiteSpace(position))
            siteUpdate = siteUpdate.Set(x => x.LastPosition, position);
        if (!string.IsNullOrWhiteSpace(pagePath))
            siteUpdate = siteUpdate.Set(x => x.LastPagePath, pagePath);

        await _sites.UpdateOneAsync(
            Builders<WidgetSiteEntity>.Filter.Eq(x => x.Id, siteId),
            siteUpdate,
            new UpdateOptions { IsUpsert = true });

        var dailyUpdate = Builders<WidgetDailyMetricEntity>.Update
            .SetOnInsert(x => x.Id, dailyId)
            .SetOnInsert(x => x.UserId, userId)
            .SetOnInsert(x => x.SiteKey, siteKey)
            .SetOnInsert(x => x.Hostname, normHost)
            .SetOnInsert(x => x.Date, dateKey)
            .Inc(x => x.Loads, isLoad ? 1L : 0L)
            .Inc(x => x.PanelOpens, isPanelOpen ? 1L : 0L);

        if (!string.IsNullOrWhiteSpace(feature))
        {
            var safeFeature = SanitizeFeatureKey(feature);
            if (!string.IsNullOrEmpty(safeFeature))
            {
                dailyUpdate = dailyUpdate.Inc($"featureUsage.{safeFeature}", 1L);
            }
        }

        await _dailyMetrics.UpdateOneAsync(
            Builders<WidgetDailyMetricEntity>.Filter.Eq(x => x.Id, dailyId),
            dailyUpdate,
            new UpdateOptions { IsUpsert = true });
    }

    public async Task<Dictionary<string, long>> GetFeatureTotalsForUserAsync(string userId)
    {
        var docs = await _dailyMetrics
            .Find(Builders<WidgetDailyMetricEntity>.Filter.Eq(x => x.UserId, userId))
            .ToListAsync();
        return AggregateFeatureTotals(docs);
    }

    public async Task<Dictionary<string, long>> GetGlobalFeatureTotalsAsync()
    {
        var docs = await _dailyMetrics
            .Find(Builders<WidgetDailyMetricEntity>.Filter.Empty)
            .ToListAsync();
        return AggregateFeatureTotals(docs);
    }

    private static Dictionary<string, long> AggregateFeatureTotals(List<WidgetDailyMetricEntity> docs)
    {
        var totals = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var doc in docs)
        {
            if (doc.FeatureUsage == null) continue;
            foreach (var kv in doc.FeatureUsage)
            {
                totals[kv.Key] = totals.GetValueOrDefault(kv.Key) + kv.Value;
            }
        }
        return totals
            .OrderByDescending(kv => kv.Value)
            .ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    public async Task BlockSiteAsync(string siteKey, string hostname, string adminId, string? reason)
    {
        var normHost = NormalizeHostname(hostname);
        var siteId = BuildSiteId(siteKey, normHost);
        var now = DateTime.UtcNow;

        var update = Builders<WidgetSiteEntity>.Update
            .Set(x => x.IsBlocked, true)
            .Set(x => x.BlockedAt, now)
            .Set(x => x.BlockedByAdminId, adminId)
            .Set(x => x.BlockedReason, string.IsNullOrWhiteSpace(reason) ? "Blocked by administrator" : reason.Trim());

        await _sites.UpdateOneAsync(Builders<WidgetSiteEntity>.Filter.Eq(x => x.Id, siteId), update);
    }

    public async Task UnblockSiteAsync(string siteKey, string hostname)
    {
        var normHost = NormalizeHostname(hostname);
        var siteId = BuildSiteId(siteKey, normHost);

        var update = Builders<WidgetSiteEntity>.Update
            .Set(x => x.IsBlocked, false)
            .Unset(x => x.BlockedAt)
            .Unset(x => x.BlockedByAdminId)
            .Unset(x => x.BlockedReason);

        await _sites.UpdateOneAsync(Builders<WidgetSiteEntity>.Filter.Eq(x => x.Id, siteId), update);
    }

    public async Task BlockGlobalDomainAsync(string hostname, string adminId, string? reason)
    {
        var normHost = NormalizeHostname(hostname);
        if (string.IsNullOrEmpty(normHost)) return;

        var now = DateTime.UtcNow;
        var entity = new BlockedDomainEntity
        {
            Id = normHost,
            Domain = normHost,
            Reason = string.IsNullOrWhiteSpace(reason) ? "Blocked globally by administrator" : reason.Trim(),
            BlockedByAdminId = adminId,
            BlockedAt = now
        };

        await _blockedDomains.ReplaceOneAsync(
            Builders<BlockedDomainEntity>.Filter.Eq(x => x.Id, normHost),
            entity,
            new ReplaceOptions { IsUpsert = true });

        // Also reflect block status on existing matching site entries for clarity in UI
        var matchingUpdate = Builders<WidgetSiteEntity>.Update
            .Set(x => x.IsBlocked, true)
            .Set(x => x.BlockedAt, now)
            .Set(x => x.BlockedByAdminId, adminId)
            .Set(x => x.BlockedReason, entity.Reason);

        await _sites.UpdateManyAsync(
            Builders<WidgetSiteEntity>.Filter.Eq(x => x.Hostname, normHost),
            matchingUpdate);
    }

    public async Task UnblockGlobalDomainAsync(string hostname)
    {
        var normHost = NormalizeHostname(hostname);
        await _blockedDomains.DeleteOneAsync(Builders<BlockedDomainEntity>.Filter.Eq(x => x.Id, normHost));

        var matchingUpdate = Builders<WidgetSiteEntity>.Update
            .Set(x => x.IsBlocked, false)
            .Unset(x => x.BlockedAt)
            .Unset(x => x.BlockedByAdminId)
            .Unset(x => x.BlockedReason);

        await _sites.UpdateManyAsync(
            Builders<WidgetSiteEntity>.Filter.Eq(x => x.Hostname, normHost),
            matchingUpdate);
    }

    private static string SanitizeFeatureKey(string feature)
    {
        return string.Concat(feature.Trim().ToLowerInvariant()
            .Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-'));
    }
}
