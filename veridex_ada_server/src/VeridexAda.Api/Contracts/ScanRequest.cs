namespace VeridexAda.Api.Contracts;

public record ScanRequest
{
    public required string Url { get; init; }
    public int MaxPages { get; init; } = 1;
    public string? Standard { get; init; } = "all";
    public string? Source { get; init; }
    public string? Repository { get; init; }
    public string? Branch { get; init; }
    public int? PrNumber { get; init; }
    public string? CommitSha { get; init; }
}
