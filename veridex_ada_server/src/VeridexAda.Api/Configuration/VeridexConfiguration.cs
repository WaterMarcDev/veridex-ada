namespace VeridexAda.Api.Configuration;

public class VeridexConfiguration
{
    public string DataDirectory { get; set; } = "./data";
    public string? PublicUrl { get; set; }
    public CorsConfiguration Cors { get; set; } = new();
    public MongoDbConfiguration MongoDb { get; set; } = new();
    public JwtConfiguration Jwt { get; set; } = new();
    public AdminSeedConfiguration Admin { get; set; } = new();
    public CiCdConfiguration CiCd { get; set; } = new();
}

public class CorsConfiguration
{
    public bool Enabled { get; set; } = true;
    public List<string> AllowedOrigins { get; set; } = new() { "*" };
}

public class MongoDbConfiguration
{
    public string? ConnectionString { get; set; }
    public string DatabaseName { get; set; } = "ada_tool_veridex";
    public string CollectionName { get; set; } = "scans";
}

public class JwtConfiguration
{
    public string? Secret { get; set; }
    public string Issuer { get; set; } = "VeridexAda";
    public string Audience { get; set; } = "VeridexAdaClients";
    public int AccessTokenMinutes { get; set; } = 120;
    public int RefreshTokenDays { get; set; } = 30;
}

public class AdminSeedConfiguration
{
    public string Email { get; set; } = "admin@veridexsolutions.ai";
    public string Password { get; set; } = "VeriDexAdmin@2026!";
    public string Name { get; set; } = "VeriDex Administrator";
}

public class CiCdConfiguration
{
    public string? AdminSecret { get; set; }
    public string KeysCollectionName { get; set; } = "ci_keys";
    public bool ExposeOpenApi { get; set; } = true;
}
