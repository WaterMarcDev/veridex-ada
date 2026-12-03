namespace VeridexAda.Api.Contracts;

public record WidgetTelemetryRequest
{
    public required string SiteKey { get; init; }
    public string? Host { get; init; }
    public required string Event { get; init; } // "load" | "panel_open" | "feature_toggle"
    public string? Feature { get; init; }
    public string? PagePath { get; init; }
    public string? WidgetVersion { get; init; }
    public string? Position { get; init; }
}

public record WidgetConfigResponse
{
    public required bool Allowed { get; init; }
    public string? Reason { get; init; }
}

public record WidgetSiteDto
{
    public required string Id { get; init; }
    public required string UserId { get; init; }
    public string? UserEmail { get; init; }
    public required string SiteKey { get; init; }
    public required string Hostname { get; init; }
    public required DateTime FirstSeenAt { get; init; }
    public required DateTime LastSeenAt { get; init; }
    public required long TotalLoads { get; init; }
    public required long PanelOpens { get; init; }
    public string? LastWidgetVersion { get; init; }
    public string? LastPosition { get; init; }
    public string? LastPagePath { get; init; }
    public required bool IsBlocked { get; init; }
    public string? BlockedReason { get; init; }
    public DateTime? BlockedAt { get; init; }
}

public record UserWidgetSummaryResponse
{
    public required string WidgetKey { get; init; }
    public required int TotalSites { get; init; }
    public required int ActiveSites { get; init; }
    public required int BlockedSites { get; init; }
    public required long TotalLoads { get; init; }
    public required long TotalPanelOpens { get; init; }
    public required List<WidgetSiteDto> Sites { get; init; }
    public required Dictionary<string, long> TopFeatures { get; init; }
}
