namespace VeridexAda.Api.Contracts;

public record CreateCiKeyRequest
{
    public required string Name { get; init; }
    public string? CreatedBy { get; init; }
}

public record CiKeySummary
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string KeyPrefix { get; init; }
    public string? CreatedBy { get; init; }
    public required bool IsActive { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? LastUsedAt { get; init; }
    public DateTime? RevokedAt { get; init; }
}

public record CreateCiKeyResponse
{
    public required CiKeySummary Key { get; init; }
    public required string ApiKey { get; init; }
    public required string Notice { get; init; }
}

public record CiMetadata
{
    public string? Source { get; init; }
    public string? Repository { get; init; }
    public string? Branch { get; init; }
    public int? PrNumber { get; init; }
    public string? CommitSha { get; init; }
    public string? CiKeyId { get; init; }
    public string? CiKeyName { get; init; }
}

public record ViolationImpactSummary
{
    public required int Critical { get; init; }
    public required int Serious { get; init; }
    public required int Moderate { get; init; }
    public required int Minor { get; init; }
    public required int Unknown { get; init; }
    public required int TotalViolations { get; init; }
    public required int TotalFailingNodes { get; init; }
}

public record CiPolicyResult
{
    public required bool Passed { get; init; }
    public int? MinScore { get; init; }
    public int? MaxCritical { get; init; }
    public int? MaxSerious { get; init; }
    public required int Score { get; init; }
    public required int CriticalCount { get; init; }
    public required int SeriousCount { get; init; }
    public required List<string> FailureReasons { get; init; }
}

public record CiScanAcceptedResponse
{
    public required string Id { get; init; }
    public required string Status { get; init; }
    public required string Url { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required string PollUrl { get; init; }
    public CiMetadata? CiMetadata { get; init; }
}

public record CiScanGateResponse
{
    public required ScanResponse Scan { get; init; }
    public ViolationImpactSummary? Summary { get; init; }
    public CiPolicyResult? Policy { get; init; }
}

public record CiIngestRequest
{
    public required string Url { get; init; }
    public string? Standard { get; init; } = "all";
    public int MaxPages { get; init; } = 1;
    public required ScanResult Result { get; init; }
    public string? Source { get; init; } = "ci";
    public string? Repository { get; init; }
    public string? Branch { get; init; }
    public int? PrNumber { get; init; }
    public string? CommitSha { get; init; }
    public int? MinScore { get; init; }
    public int? MaxCritical { get; init; }
    public int? MaxSerious { get; init; }
}
