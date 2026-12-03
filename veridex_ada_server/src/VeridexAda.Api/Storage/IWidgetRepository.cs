namespace VeridexAda.Api.Storage;

public interface IWidgetRepository
{
    Task<WidgetSiteEntity?> GetSiteAsync(string siteKey, string hostname);
    Task<List<WidgetSiteEntity>> GetSitesByUserAsync(string userId);
    Task<List<WidgetSiteEntity>> GetAllSitesAsync();
    Task<List<BlockedDomainEntity>> GetBlockedDomainsAsync();
    Task<(bool Allowed, string? Reason)> CheckAccessAsync(string? siteKey, string hostname);

    Task RecordTelemetryAsync(
        string userId,
        string? userEmail,
        string siteKey,
        string hostname,
        string eventType,
        string? feature,
        string? pagePath,
        string? widgetVersion,
        string? position);

    Task<Dictionary<string, long>> GetFeatureTotalsForUserAsync(string userId);
    Task<Dictionary<string, long>> GetGlobalFeatureTotalsAsync();

    Task BlockSiteAsync(string siteKey, string hostname, string adminId, string? reason);
    Task UnblockSiteAsync(string siteKey, string hostname);
    Task BlockGlobalDomainAsync(string hostname, string adminId, string? reason);
    Task UnblockGlobalDomainAsync(string hostname);
}
