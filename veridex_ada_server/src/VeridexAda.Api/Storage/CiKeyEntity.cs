namespace VeridexAda.Api.Storage;

/// <summary>
/// Persisted API key record for CI/CD integrations. Plaintext keys are never stored.
/// </summary>
public class CiKeyEntity
{
    public required string Id { get; init; }
    public required string Name { get; set; }
    public required string KeyPrefix { get; set; }
    public required string KeyHash { get; set; }
    public string? CreatedBy { get; set; }
    public bool IsActive { get; set; } = true;
    public required DateTime CreatedAt { get; init; }
    public DateTime? LastUsedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}
