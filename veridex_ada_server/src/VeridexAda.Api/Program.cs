using VeridexAda.Api.Configuration;
using VeridexAda.Api.Reporting;
using VeridexAda.Api.Scanning;
using VeridexAda.Api.Services;
using VeridexAda.Api.Storage;

var builder = WebApplication.CreateBuilder(args);

// Configuration
var config = new VeridexConfiguration();
builder.Configuration.Bind("Veridex", config);

// Ensure data directory exists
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
builder.Services.AddSingleton<IScanRepository>(sp => new FileScanRepository(dataDirectory));
builder.Services.AddSingleton<AccessibilityScanner>();
builder.Services.AddScoped<PdfReportGenerator>();
builder.Services.AddScoped<ScanService>();

var app = builder.Build();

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
