namespace VeridexAda.Api.Storage;

public class RefreshTokenEntry
{
    public required string TokenHash { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime ExpiresAt { get; init; }
}

public class UserEntity
{
    public required string Id { get; init; }
    public required string Email { get; init; }
    public required string Name { get; set; }
    public required string PasswordHash { get; set; }
    public string Role { get; set; } = "user"; // "user" | "admin"
    public required string WidgetKey { get; set; }
    public bool IsActive { get; set; } = true;
    public required DateTime CreatedAt { get; init; }
    public DateTime? LastLoginAt { get; set; }
    public List<RefreshTokenEntry> RefreshTokens { get; set; } = new();
}
