namespace VeridexAda.Api.Storage;

public class WidgetSiteEntity
{
    public required string Id { get; init; } // "{siteKey}::{hostname}"
    public required string UserId { get; init; }
    public string? UserEmail { get; set; }
    public required string SiteKey { get; init; }
    public required string Hostname { get; init; }
    public required DateTime FirstSeenAt { get; init; }
    public required DateTime LastSeenAt { get; set; }
    public long TotalLoads { get; set; }
    public long PanelOpens { get; set; }
    public string? LastWidgetVersion { get; set; }
    public string? LastPosition { get; set; }
    public string? LastPagePath { get; set; }
    public bool IsBlocked { get; set; }
    public string? BlockedReason { get; set; }
    public DateTime? BlockedAt { get; set; }
    public string? BlockedByAdminId { get; set; }
}

public class BlockedDomainEntity
{
    public required string Id { get; init; } // normalized hostname
    public required string Domain { get; init; }
    public string? Reason { get; set; }
    public string? BlockedByAdminId { get; set; }
    public required DateTime BlockedAt { get; init; }
}

public class WidgetDailyMetricEntity
{
    public required string Id { get; init; } // "{siteKey}::{hostname}::{yyyy-MM-dd}"
    public required string UserId { get; init; }
    public required string SiteKey { get; init; }
    public required string Hostname { get; init; }
    public required string Date { get; init; }
    public long Loads { get; set; }
    public long PanelOpens { get; set; }
    public Dictionary<string, long> FeatureUsage { get; set; } = new();
}
