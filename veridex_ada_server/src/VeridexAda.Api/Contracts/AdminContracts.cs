namespace VeridexAda.Api.Contracts;

public record AdminOverviewResponse
{
    public required int TotalUsers { get; init; }
    public required int ActiveUsers { get; init; }
    public required int TotalScans { get; init; }
    public required int CompletedScans { get; init; }
    public required int AverageComplianceScore { get; init; }
    public required int TotalWidgetSites { get; init; }
    public required int ActiveWidgetSites7d { get; init; }
    public required int BlockedWidgetSites { get; init; }
    public required long TotalWidgetLoads { get; init; }
    public required long TotalPanelOpens { get; init; }
    public required Dictionary<string, long> TopFeatures { get; init; }
    public required List<AdminRecentScanDto> RecentScans { get; init; }
}

public record AdminRecentScanDto
{
    public required string Id { get; init; }
    public required string Url { get; init; }
    public required string Status { get; init; }
    public string? UserEmail { get; init; }
    public int? Score { get; init; }
    public int? ViolationCount { get; init; }
    public required DateTime CreatedAt { get; init; }
    public CiMetadata? CiMetadata { get; init; }
}

public record AdminUserSummaryDto
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Email { get; init; }
    public required string Role { get; init; }
    public required string WidgetKey { get; init; }
    public required bool IsActive { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? LastLoginAt { get; init; }
    public required int ScanCount { get; init; }
    public required int AverageScore { get; init; }
    public required int WidgetSiteCount { get; init; }
    public required int ActiveWidgetSiteCount { get; init; }
    public required long TotalWidgetLoads { get; init; }
    public required List<WidgetSiteDto> WidgetSites { get; init; }
}

public record UpdateUserStatusRequest(bool IsActive);

public record AdminBlockWidgetRequest
{
    public required string Hostname { get; init; }
    public string? SiteKey { get; init; }
    public bool GlobalBlock { get; init; } = true;
    public string? Reason { get; init; }
}

public record AdminUnblockWidgetRequest
{
    public required string Hostname { get; init; }
    public string? SiteKey { get; init; }
    public bool GlobalUnblock { get; init; } = true;
}

public record BlockedDomainDto
{
    public required string Domain { get; init; }
    public string? Reason { get; init; }
    public required DateTime BlockedAt { get; init; }
}

public record AdminWidgetInventoryResponse
{
    public required List<WidgetSiteDto> Sites { get; init; }
    public required List<BlockedDomainDto> BlockedDomains { get; init; }
}
