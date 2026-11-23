namespace VeridexAda.Api.Contracts;

public record ScanRequest
{
    public required string Url { get; init; }
    public int MaxPages { get; init; } = 1;
    public string? Standard { get; init; } = "all";
}
