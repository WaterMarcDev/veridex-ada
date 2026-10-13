namespace VeridexAda.Api.Contracts;

public record ScanRequest
{
    public required string Url { get; init; }
}
