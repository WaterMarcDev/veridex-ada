using VeridexAda.Api.Contracts;

namespace VeridexAda.Api.Storage;

public class ScanEntity
{
    public required string Id { get; init; }
    public string? UserId { get; set; }
    public string? UserEmail { get; set; }
    public required string Url { get; init; }
    public required string Status { get; set; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; set; }
    public int MaxPages { get; set; } = 1;
    public string? Standard { get; set; } = "all";
    public ScanResult? Result { get; set; }
    public string? Error { get; set; }
    public CiMetadata? CiMetadata { get; set; }
}
