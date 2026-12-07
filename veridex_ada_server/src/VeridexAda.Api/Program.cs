using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using VeridexAda.Api.Configuration;
using VeridexAda.Api.Reporting;
using VeridexAda.Api.Scanning;
using VeridexAda.Api.Security;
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

static string? FirstNonEmpty(params string?[] values) =>
    values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();

config.CiCd.AdminSecret = FirstNonEmpty(
    builder.Configuration["CI_ADMIN_SECRET"],
    builder.Configuration["Veridex:CiCd:AdminSecret"],
    config.CiCd.AdminSecret);

config.CiCd.KeysCollectionName = FirstNonEmpty(
    builder.Configuration["MONGODB_CI_KEYS_COLLECTION"],
    builder.Configuration["Veridex:CiCd:KeysCollectionName"],
    config.CiCd.KeysCollectionName) ?? "ci_keys";

if (bool.TryParse(builder.Configuration["CICD_EXPOSE_OPENAPI"], out var exposeOpenApiEnv))
{
    config.CiCd.ExposeOpenApi = exposeOpenApiEnv;
}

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
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info = new OpenApiInfo
        {
            Title = "VeriDex ADA — CI/CD & Accessibility Audit API",
            Version = "v1",
            Description = "Automated WCAG 2.1/2.2 & Section 508 compliance scanning API for CI/CD pipelines. Authenticate scans via X-Api-Key (vk_ci_...) and manage keys via X-Admin-Secret or an Admin Bearer JWT."
        };

        // Relative root keeps Swagger "Try it out" working across both localhost and Nginx reverse proxies.
        document.Servers = new List<OpenApiServer>
        {
            new() { Url = "/" }
        };

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["ApiKeyAuth"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            Name = "X-Api-Key",
            In = ParameterLocation.Header,
            Description = "CI/CD pipeline API key (vk_ci_...) used on /api/ci/scans, /api/ci/ingest, and /api/Scans/*"
        };
        document.Components.SecuritySchemes["AdminSecretAuth"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            Name = "X-Admin-Secret",
            In = ParameterLocation.Header,
            Description = "Platform admin secret for issuing, rotating, and revoking CI API keys (/api/ci/keys*)"
        };
        document.Components.SecuritySchemes["BearerAuth"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Admin JWT returned by POST /api/Auth/login (alternative to X-Admin-Secret for managing CI keys)"
        };

        // Attach explicit security requirements per endpoint so Swagger UI shows lock icons
        // and automatically sends the authorized headers on Execute.
        if (document.Paths != null)
        {
            foreach (var (pathKey, pathItem) in document.Paths)
            {
                if (pathItem.Operations == null)
                {
                    continue;
                }

                var isKeyAdmin = pathKey.StartsWith("/api/ci/keys", StringComparison.OrdinalIgnoreCase);
                var isCiScan = pathKey.StartsWith("/api/ci/", StringComparison.OrdinalIgnoreCase) && !isKeyAdmin;
                var isScans = pathKey.StartsWith("/api/Scans", StringComparison.OrdinalIgnoreCase);

                if (!isKeyAdmin && !isCiScan && !isScans)
                {
                    continue;
                }

                foreach (var operation in pathItem.Operations.Values)
                {
                    operation.Security ??= new List<OpenApiSecurityRequirement>();
                    if (isKeyAdmin)
                    {
                        operation.Security.Add(new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference("BearerAuth", document)] = new List<string>()
                        });
                        operation.Security.Add(new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference("AdminSecretAuth", document)] = new List<string>()
                        });
                    }
                    else if (isCiScan)
                    {
                        operation.Security.Add(new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference("ApiKeyAuth", document)] = new List<string>()
                        });
                    }
                    else if (isScans)
                    {
                        operation.Security.Add(new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference("ApiKeyAuth", document)] = new List<string>()
                        });
                        operation.Security.Add(new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference("BearerAuth", document)] = new List<string>()
                        });
                    }
                }
            }
        }

        return Task.CompletedTask;
    });
});

// Authentication & Authorization (JWT Bearer + CI X-Api-Key)
const string dualAuthScheme = "VeridexAuth";
var signingKeyBytes = AuthService.DeriveSigningKey(config.Jwt.Secret);
builder.Services
    .AddAuthentication(dualAuthScheme)
    .AddPolicyScheme(dualAuthScheme, "JWT Bearer or CI API Key", options =>
    {
        options.ForwardDefaultSelector = context =>
            context.Request.Headers.ContainsKey(CiApiKeyAuthenticationDefaults.HeaderName)
                ? CiApiKeyAuthenticationDefaults.AuthenticationScheme
                : JwtBearerDefaults.AuthenticationScheme;
    })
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
    })
    .AddScheme<AuthenticationSchemeOptions, CiApiKeyAuthenticationHandler>(
        CiApiKeyAuthenticationDefaults.AuthenticationScheme, _ => { });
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
    builder.Services.AddSingleton<ICiKeyRepository>(sp =>
    {
        var logger = sp.GetRequiredService<ILogger<MongoCiKeyRepository>>();
        return new MongoCiKeyRepository(mongoUri!, mongoDbName, config.CiCd.KeysCollectionName, logger);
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
    builder.Services.AddSingleton<ICiKeyRepository>(sp => new FileCiKeyRepository(dataDirectory));
    builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();
    builder.Services.AddSingleton<IWidgetRepository, InMemoryWidgetRepository>();
}

// Register Application Services
builder.Services.AddSingleton<WidgetAccessCache>();
builder.Services.AddSingleton<ScanProgressTracker>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<AccessibilityScanner>();
builder.Services.AddScoped<PdfReportGenerator>();
builder.Services.AddScoped<CiKeyService>();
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
        if (app.Services.GetRequiredService<ICiKeyRepository>() is MongoCiKeyRepository mongoKeyRepo)
            await mongoKeyRepo.EnsureIndexesAsync();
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
if (app.Environment.IsDevelopment() || config.CiCd.ExposeOpenApi)
{
    app.MapOpenApi("/openapi/{documentName}.json").ExcludeFromDescription();
    app.MapOpenApi("/api/openapi/{documentName}.json").ExcludeFromDescription();

    app.MapGet("/swagger", () => Results.Redirect("/swagger/index.html", permanent: false))
        .ExcludeFromDescription();
    app.MapGet("/api/swagger", () => Results.Redirect("/api/swagger/index.html", permanent: false))
        .ExcludeFromDescription();

    static Task WriteSwaggerUiAsync(HttpContext ctx, string specUrl)
    {
        ctx.Response.ContentType = "text/html; charset=utf-8";
        return ctx.Response.WriteAsync($$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
              <meta charset="UTF-8" />
              <title>VeriDex ADA API — Swagger UI</title>
              <link rel="stylesheet" href="https://unpkg.com/swagger-ui-dist@5/swagger-ui.css" />
            </head>
            <body>
              <div id="swagger-ui"></div>
              <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-bundle.js"></script>
              <script>
                window.ui = SwaggerUIBundle({
                  url: '{{specUrl}}',
                  dom_id: '#swagger-ui',
                  persistAuthorization: true
                });
              </script>
            </body>
            </html>
            """);
    }

    app.MapGet("/swagger/index.html", (HttpContext ctx) => WriteSwaggerUiAsync(ctx, "/openapi/v1.json"))
        .ExcludeFromDescription();
    app.MapGet("/api/swagger/index.html", (HttpContext ctx) => WriteSwaggerUiAsync(ctx, "/api/openapi/v1.json"))
        .ExcludeFromDescription();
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
    }).ExcludeFromDescription();
}

app.MapControllers();

if (Directory.Exists(wwwrootPath) && File.Exists(Path.Combine(wwwrootPath, "index.html")))
{
    app.MapFallbackToFile("index.html");
}

app.Run();

// Make Program class accessible to tests
public partial class Program { }
