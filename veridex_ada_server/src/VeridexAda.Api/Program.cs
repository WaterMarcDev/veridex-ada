using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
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

config.Jwt.Secret = builder.Configuration["JWT_SECRET"]
    ?? builder.Configuration["Veridex:Jwt:Secret"]
    ?? config.Jwt.Secret;

config.Admin.Email = builder.Configuration["ADMIN_EMAIL"]
    ?? builder.Configuration["Veridex:Admin:Email"]
    ?? config.Admin.Email;

config.Admin.Password = builder.Configuration["ADMIN_PASSWORD"]
    ?? builder.Configuration["Veridex:Admin:Password"]
    ?? config.Admin.Password;

config.Admin.Name = builder.Configuration["ADMIN_NAME"]
    ?? builder.Configuration["Veridex:Admin:Name"]
    ?? config.Admin.Name;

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

// Ensure local fallback data directory exists
var dataDirectory = Path.IsPathRooted(config.DataDirectory)
    ? config.DataDirectory
    : Path.Combine(Directory.GetCurrentDirectory(), config.DataDirectory);

if (!Directory.Exists(dataDirectory))
{
    Directory.CreateDirectory(dataDirectory);
}

// Add services to the container
builder.Services.AddSingleton(config);
builder.Services.AddMemoryCache();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

// Authentication & Authorization (JWT Bearer)
var signingKeyBytes = AuthService.DeriveSigningKey(config.Jwt.Secret);
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
            ValidateIssuer = true,
            ValidIssuer = config.Jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = config.Jwt.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

// Configure CORS
builder.Services.AddCors(options =>
{
    if (config.Cors.Enabled)
    {
        options.AddDefaultPolicy(policy =>
        {
            if (config.Cors.AllowedOrigins.Contains("*"))
            {
                policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader()
                      .WithExposedHeaders("Content-Disposition", "Content-Length");
            }
            else
            {
                policy.WithOrigins(config.Cors.AllowedOrigins.ToArray())
                      .AllowAnyMethod()
                      .AllowAnyHeader()
                      .AllowCredentials()
                      .WithExposedHeaders("Content-Disposition", "Content-Length");
            }
        });
    }

    options.AddPolicy("WidgetPublicCors", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Register Repositories
if (useMongoDb)
{
    builder.Services.AddSingleton<IScanRepository>(sp =>
    {
        var logger = sp.GetRequiredService<ILogger<MongoScanRepository>>();
        return new MongoScanRepository(mongoUri!, mongoDbName, mongoCollectionName, logger);
    });
    builder.Services.AddSingleton<IUserRepository>(sp =>
    {
        var logger = sp.GetRequiredService<ILogger<MongoUserRepository>>();
        return new MongoUserRepository(mongoUri!, mongoDbName, logger);
    });
    builder.Services.AddSingleton<IWidgetRepository>(sp =>
    {
        var logger = sp.GetRequiredService<ILogger<MongoWidgetRepository>>();
        return new MongoWidgetRepository(mongoUri!, mongoDbName, logger);
    });
}
else
{
    builder.Services.AddSingleton<IScanRepository>(sp => new FileScanRepository(dataDirectory));
    builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();
    builder.Services.AddSingleton<IWidgetRepository, InMemoryWidgetRepository>();
}

// Register Application Services
builder.Services.AddSingleton<WidgetAccessCache>();
builder.Services.AddSingleton<ScanProgressTracker>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<AccessibilityScanner>();
builder.Services.AddScoped<PdfReportGenerator>();
builder.Services.AddScoped<ScanService>();

var app = builder.Build();

// Ensure MongoDB indexes
if (app.Services.GetRequiredService<IScanRepository>() is MongoScanRepository mongoScanRepo)
{
    app.Logger.LogInformation("Using MongoDB storage backend (Database: {Database}, Collection: {Collection})", mongoDbName, mongoCollectionName);
    try
    {
        await mongoScanRepo.EnsureIndexesAsync();
        if (app.Services.GetRequiredService<IUserRepository>() is MongoUserRepository mongoUserRepo)
            await mongoUserRepo.EnsureIndexesAsync();
        if (app.Services.GetRequiredService<IWidgetRepository>() is MongoWidgetRepository mongoWidgetRepo)
            await mongoWidgetRepo.EnsureIndexesAsync();
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "MongoDB index initialization deferred. Will retry on first database operation.");
    }
}
else
{
    app.Logger.LogInformation("MONGODB_URI not configured; using local fallback repositories.");
}

// Seed initial Admin user if none exists
await app.Services.GetRequiredService<AuthService>().SeedDefaultAdminAsync();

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
app.UseAuthentication();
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
