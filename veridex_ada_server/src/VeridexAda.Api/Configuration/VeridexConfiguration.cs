namespace VeridexAda.Api.Configuration;

public class VeridexConfiguration
{
    public string DataDirectory { get; set; } = "./data";
    public string? PublicUrl { get; set; }
    public CorsConfiguration Cors { get; set; } = new();
    public MongoDbConfiguration MongoDb { get; set; } = new();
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

public class CiCdConfiguration
{
    public string? AdminSecret { get; set; }
    public string KeysCollectionName { get; set; } = "ci_keys";
    public bool ExposeOpenApi { get; set; } = true;
}
