namespace VeridexAda.Api.Contracts;

public record ScanProgress
{
    public required string Stage { get; init; }
    public required string Message { get; init; }
    public required int Percent { get; init; }
    public int PagesCompleted { get; init; }
    public int PagesDiscovered { get; init; }
    public int MaxPages { get; init; }
    public string? CurrentUrl { get; init; }
    public DateTime UpdatedAt { get; init; } = DateTime.UtcNow;
}

public record ScanResponse
{
    public required string Id { get; init; }
    public required string Status { get; init; }
    public required string Url { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public ScanResult? Result { get; init; }
    public string? Error { get; init; }
    public ScanProgress? Progress { get; init; }
    public ViolationImpactSummary? Summary { get; init; }
    public CiMetadata? CiMetadata { get; init; }
}

public record ScanResult
{
    public required int Score { get; init; }
    public required string ScoringVersion { get; init; }
    public string? Standard { get; init; }
    public required int ViolationCount { get; init; }
    public required int PassCount { get; init; }
    public required int IncompleteCount { get; init; }
    public required List<Violation> Violations { get; init; }
    public required List<Pass> Passes { get; init; }
    public required List<Incomplete> Incomplete { get; init; }
    public required PageMetadata Metadata { get; init; }
    public required double ScanDurationSeconds { get; init; }
    public List<PageScanSummary>? ScannedPages { get; init; }
    public bool AuthWallDetected { get; init; }
    public string? AuthWallReason { get; init; }
    public int RedirectedToLoginCount { get; init; }
    public int SkippedDuplicatePagesCount { get; init; }
    public string? AuthenticatedModeUsed { get; init; }
}

public record PageScanSummary
{
    public required string Url { get; init; }
    public required string Title { get; init; }
    public required int Score { get; init; }
    public required int ViolationCount { get; init; }
    public required int PassCount { get; init; }
    public required double ScanDurationSeconds { get; init; }
}

public record Violation
{
    public required string Id { get; init; }
    public required string Impact { get; init; }
    public required string Description { get; init; }
    public required string Help { get; init; }
    public required string HelpUrl { get; init; }
    public required List<string> Tags { get; init; }
    public required List<ViolationNode> Nodes { get; init; }
}

public record ViolationNode
{
    public required string Html { get; init; }
    public required string Target { get; init; }
    public required string FailureSummary { get; init; }
}

public record Pass
{
    public required string Id { get; init; }
    public required string Description { get; init; }
    public required string Help { get; init; }
    public required int NodeCount { get; init; }
}

public record Incomplete
{
    public required string Id { get; init; }
    public required string Impact { get; init; }
    public required string Description { get; init; }
    public required string Help { get; init; }
    public required int NodeCount { get; init; }
}

public record PageMetadata
{
    public required string Title { get; init; }
    public required string Url { get; init; }
    public required DateTime ScannedAt { get; init; }
}
