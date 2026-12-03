using VeridexAda.Api.Configuration;
using VeridexAda.Api.Reporting;
using VeridexAda.Api.Scanning;
using VeridexAda.Api.Services;
using VeridexAda.Api.Storage;

DotEnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

// Configuration
var config = new VeridexConfiguration();
builder.Configuration.Bind("Veridex", config);

var mongoUri = builder.Configuration["MONGODB_URI"]
    ?? builder.Configuration["Veridex:MongoDb:ConnectionString"]
    ?? config.MongoDb.ConnectionString;

var mongoDbName = builder.Configuration["MONGODB_DB"]
    ?? builder.Configuration["Veridex:MongoDb:DatabaseName"]
    ?? config.MongoDb.DatabaseName;

var mongoCollectionName = builder.Configuration["MONGODB_COLLECTION"]
    ?? builder.Configuration["Veridex:MongoDb:CollectionName"]
    ?? config.MongoDb.CollectionName;

var useMongoDb = !string.IsNullOrWhiteSpace(mongoUri);

// Ensure local fallback/migration data directory exists
var dataDirectory = Path.IsPathRooted(config.DataDirectory)
    ? config.DataDirectory
    : Path.Combine(Directory.GetCurrentDirectory(), config.DataDirectory);

if (!Directory.Exists(dataDirectory))
{
    Directory.CreateDirectory(dataDirectory);
}

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

// Configure CORS
if (config.Cors.Enabled)
{
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
        {
            if (config.Cors.AllowedOrigins.Contains("*"))
            {
                policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader();
            }
            else
            {
                policy.WithOrigins(config.Cors.AllowedOrigins.ToArray())
                      .AllowAnyMethod()
                      .AllowAnyHeader()
                      .AllowCredentials();
            }
        });
    });
}

// Register services
if (useMongoDb)
{
    builder.Services.AddSingleton<IScanRepository>(sp =>
    {
        var logger = sp.GetRequiredService<ILogger<MongoScanRepository>>();
        return new MongoScanRepository(mongoUri!, mongoDbName, mongoCollectionName, logger);
    });
}
else
{
    builder.Services.AddSingleton<IScanRepository>(sp => new FileScanRepository(dataDirectory));
}

builder.Services.AddSingleton<AccessibilityScanner>();
builder.Services.AddScoped<PdfReportGenerator>();
builder.Services.AddScoped<ScanService>();

var app = builder.Build();

// Ensure MongoDB indexes & migrate any legacy JSON files if MongoDB is empty
if (app.Services.GetRequiredService<IScanRepository>() is MongoScanRepository mongoRepo)
{
    app.Logger.LogInformation("Using MongoDB storage backend (Database: {Database}, Collection: {Collection})", mongoDbName, mongoCollectionName);
    try
    {
        await mongoRepo.EnsureIndexesAsync();
        await mongoRepo.ImportLegacyJsonFilesAsync(dataDirectory);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "MongoDB startup initialization deferred. Will retry on first database operation.");
    }
}
else
{
    app.Logger.LogInformation("MONGODB_URI not configured; using FileScanRepository at {DataDirectory}", dataDirectory);
}

// Initialize scanner (non-fatal if Playwright requires on-demand initialization)
try
{
    var scanner = app.Services.GetRequiredService<AccessibilityScanner>();
    await scanner.InitializeAsync();
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Scanner pre-initialization on startup deferred. Scans will attempt initialization on demand.");
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (config.Cors.Enabled)
{
    app.UseCors();
}

app.UseHttpsRedirection();
app.UseAuthorization();
// Serve static files and SPA if wwwroot exists
var wwwrootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
if (Directory.Exists(wwwrootPath))
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

// Explicit endpoints for embeddable widget script with CORS headers
var widgetEndpoints = new[] { "/widget/veridex-ada.js", "/api/widget/veridex-ada.js" };
foreach (var endpoint in widgetEndpoints)
{
    app.MapGet(endpoint, async (IWebHostEnvironment env, HttpContext context) =>
    {
        var candidates = new[]
        {
            Path.Combine(env.WebRootPath ?? "", "widget", "veridex-ada.js"),
            Path.Combine(env.ContentRootPath, "wwwroot", "widget", "veridex-ada.js"),
            Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "widget", "veridex-ada.js"),
            Path.Combine(AppContext.BaseDirectory, "wwwroot", "widget", "veridex-ada.js")
        };

        var filePath = candidates.FirstOrDefault(File.Exists);
        if (filePath != null)
        {
            context.Response.Headers.Append("Access-Control-Allow-Origin", "*");
            context.Response.Headers.Append("Cache-Control", "public, max-age=3600");
            context.Response.ContentType = "application/javascript; charset=utf-8";
            await context.Response.SendFileAsync(filePath);
        }
        else
        {
            context.Response.StatusCode = 404;
        }
    });
}

app.MapControllers();

if (Directory.Exists(wwwrootPath) && File.Exists(Path.Combine(wwwrootPath, "index.html")))
{
    app.MapFallbackToFile("index.html");
}

app.Run();

// Make Program class accessible to tests
public partial class Program { }
