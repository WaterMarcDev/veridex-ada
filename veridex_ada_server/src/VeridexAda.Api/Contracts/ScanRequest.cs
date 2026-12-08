namespace VeridexAda.Api.Contracts;

public record ScanAuthConfig
{
    public string Type { get; init; } = "none"; // none | form | bearer | cookie | storageState
    public string? LoginUrl { get; init; }
    public string? Username { get; init; }
    public string? Password { get; init; }
    public string? BearerToken { get; init; }
    public string? CookieHeader { get; init; }
    public string? StorageStateJson { get; init; }
    public string? UsernameSelector { get; init; }
    public string? PasswordSelector { get; init; }
    public string? SubmitSelector { get; init; }
}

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
    public ScanAuthConfig? Auth { get; init; }
}
