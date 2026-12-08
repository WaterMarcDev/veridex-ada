using System.Text.Json;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Scanning;
using VeridexAda.Api.Security;
using VeridexAda.Api.Storage;

namespace VeridexAda.Api.Services;

public class ScanService
{
    private readonly IScanRepository _repository;
    private readonly AccessibilityScanner _scanner;
    private readonly ILogger<ScanService> _logger;
    private readonly ScanProgressTracker? _progressTracker;

    public ScanService(
        IScanRepository repository,
        AccessibilityScanner scanner,
        ILogger<ScanService> logger,
        ScanProgressTracker? progressTracker = null)
    {
        _repository = repository;
        _scanner = scanner;
        _logger = logger;
        _progressTracker = progressTracker;
    }

    public async Task<ScanResponse> CreateScanAsync(
        string url,
        int maxPages = 1,
        string? standard = "all",
        string? userId = null,
        string? userEmail = null,
        CancellationToken cancellationToken = default,
        CiMetadata? ciMetadata = null,
        ScanAuthConfig? auth = null)
    {
        ValidateAuthConfig(auth, allowPrivateNetworks: false);
        var scanId = Guid.NewGuid().ToString();
        var clampedPages = Math.Clamp(maxPages, 1, 50);
        var normalizedUrl = UrlValidator.NormalizeUrl(url);
        var targetStandard = string.IsNullOrWhiteSpace(standard) ? "all" : standard.Trim().ToLowerInvariant();
        
        var entity = new ScanEntity
        {
            Id = scanId,
            UserId = userId,
            UserEmail = userEmail,
            Url = normalizedUrl,
            Status = "pending",
            MaxPages = clampedPages,
            Standard = targetStandard,
            CreatedAt = DateTime.UtcNow,
            CiMetadata = NormalizeCiMetadata(ciMetadata)
        };

        await _repository.CreateAsync(entity);

        _progressTracker?.Set(scanId, new ScanProgress
        {
            Stage = "queued",
            Message = "Audit queued in scanning engine...",
            Percent = 5,
            PagesDiscovered = 1,
            MaxPages = clampedPages,
            CurrentUrl = normalizedUrl
        });

        // Detached from HttpContext.RequestAborted so client disconnect/navigation cannot cancel the scan.
        // Credentials in `auth` stay strictly in-memory for this run and are never persisted to storage.
        _ = Task.Run(async () => await ExecuteScanAsync(entity, auth));

        return MapToResponse(entity);
    }

    public async Task<ScanResponse> IngestCiScanAsync(CiIngestRequest request, CiKeyEntity apiKey)
    {
        if (!Uri.TryCreate(request.Url.Trim(), UriKind.Absolute, out var parsedUri) ||
            (parsedUri.Scheme != Uri.UriSchemeHttp && parsedUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("Valid HTTP or HTTPS URL is required.", nameof(request));
        }

        var now = DateTime.UtcNow;
        var entity = new ScanEntity
        {
            Id = Guid.NewGuid().ToString(),
            UserId = $"ci_key:{apiKey.Id}",
            Url = parsedUri.AbsoluteUri,
            Status = "completed",
            MaxPages = Math.Clamp(request.MaxPages, 1, 50),
            Standard = string.IsNullOrWhiteSpace(request.Standard) ? "all" : request.Standard.Trim().ToLowerInvariant(),
            CreatedAt = now,
            CompletedAt = now,
            Result = request.Result,
            Error = null,
            CiMetadata = NormalizeCiMetadata(new CiMetadata
            {
                Source = string.IsNullOrWhiteSpace(request.Source) ? "ci" : request.Source,
                Repository = request.Repository,
                Branch = request.Branch,
                PrNumber = request.PrNumber,
                CommitSha = request.CommitSha,
                CiKeyId = apiKey.Id,
                CiKeyName = apiKey.Name
            })
        };

        await _repository.CreateAsync(entity);
        return MapToResponse(entity);
    }

    private async Task ExecuteScanAsync(ScanEntity entity, ScanAuthConfig? auth = null)
    {
        var scanId = entity.Id;
        using var scanTimeoutCts = new CancellationTokenSource(TimeSpan.FromMinutes(10));

        try
        {
            _logger.LogInformation("Starting scan {ScanId} for URL: {Url} (MaxPages: {MaxPages}, Standard: {Standard})", scanId, entity.Url, entity.MaxPages, entity.Standard);

            entity.Status = "scanning";
            await _repository.UpdateAsync(entity);

            var progressReporter = new SynchronousScanProgress(p => _progressTracker?.Set(scanId, p));

            var result = await _scanner.ScanUrlAsync(
                entity.Url,
                entity.MaxPages,
                entity.Standard,
                scanTimeoutCts.Token,
                progressReporter,
                allowPrivateNetworks: false,
                auth: auth);

            entity.Status = "completed";
            entity.CompletedAt = DateTime.UtcNow;
            entity.Result = result;
            entity.Error = null;

            await _repository.UpdateAsync(entity);
            _progressTracker?.Remove(scanId);

            _logger.LogInformation("Completed scan {ScanId} with score {Score}", scanId, result.Score);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error scanning {ScanId}", scanId);
            _progressTracker?.Remove(scanId);

            try
            {
                entity.Status = "failed";
                entity.CompletedAt = DateTime.UtcNow;
                entity.Error = ex is OperationCanceledException
                    ? "The audit timed out after 10 minutes. Try scanning a single page or smaller subset."
                    : ex.Message;
                await _repository.UpdateAsync(entity);
            }
            catch (Exception persistEx)
            {
                _logger.LogError(persistEx, "Failed to persist error state for scan {ScanId}", scanId);
            }
        }
    }

    private sealed class SynchronousScanProgress : IProgress<ScanProgress>
    {
        private readonly Action<ScanProgress> _onReport;
        public SynchronousScanProgress(Action<ScanProgress> onReport) => _onReport = onReport;
        public void Report(ScanProgress value) => _onReport(value);
    }

    public async Task<ScanResponse?> GetScanAsync(string id)
    {
        var entity = await _repository.GetByIdAsync(id);
        return entity != null ? MapToResponse(entity) : null;
    }

    public async Task<ScanEntity?> GetScanEntityAsync(string id)
    {
        return await _repository.GetByIdAsync(id);
    }

    public async Task<List<ScanResponse>> GetAllScansAsync(int limit = 100)
    {
        var entities = await _repository.GetAllAsync(limit);
        return entities.Select(MapToResponse).ToList();
    }

    public async Task<List<ScanResponse>> GetUserScansAsync(string userId, int limit = 100)
    {
        var entities = await _repository.GetByUserAsync(userId, limit);
        return entities.Select(MapToResponse).ToList();
    }

    public async Task<List<ScanEntity>> GetAllScanEntitiesAsync(int limit = 1000)
    {
        return await _repository.GetAllAsync(limit);
    }

    public async Task<bool> DeleteScanAsync(string id)
    {
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null)
        {
            return false;
        }

        await _repository.DeleteAsync(id);
        return true;
    }

    public async Task DeleteAllScansAsync()
    {
        await _repository.DeleteAllAsync();
    }

    public async Task DeleteUserScansAsync(string userId)
    {
        await _repository.DeleteAllByUserAsync(userId);
    }

    public ScanResponse MapToResponse(ScanEntity entity)
    {
        var liveProgress = (entity.Status is "pending" or "scanning")
            ? _progressTracker?.Get(entity.Id)
            : null;

        return new ScanResponse
        {
            Id = entity.Id,
            Status = entity.Status,
            Url = entity.Url,
            CreatedAt = entity.CreatedAt,
            CompletedAt = entity.CompletedAt,
            Result = entity.Result,
            Error = entity.Error,
            Progress = liveProgress,
            Summary = entity.Result != null ? BuildViolationSummary(entity.Result) : null,
            CiMetadata = entity.CiMetadata
        };
    }

    public static ViolationImpactSummary BuildViolationSummary(ScanResult result)
    {
        int critical = 0, serious = 0, moderate = 0, minor = 0, unknown = 0, nodes = 0;

        foreach (var violation in result.Violations)
        {
            nodes += violation.Nodes.Count;
            switch (violation.Impact.Trim().ToLowerInvariant())
            {
                case "critical":
                    critical++;
                    break;
                case "serious":
                    serious++;
                    break;
                case "moderate":
                    moderate++;
                    break;
                case "minor":
                    minor++;
                    break;
                default:
                    unknown++;
                    break;
            }
        }

        return new ViolationImpactSummary
        {
            Critical = critical,
            Serious = serious,
            Moderate = moderate,
            Minor = minor,
            Unknown = unknown,
            TotalViolations = result.ViolationCount,
            TotalFailingNodes = nodes
        };
    }

    public static CiPolicyResult? EvaluatePolicy(
        ScanResponse scan,
        int? minScore = null,
        int? maxCritical = null,
        int? maxSerious = null)
    {
        if (scan.Status != "completed" || scan.Result == null)
        {
            return null;
        }

        var summary = scan.Summary ?? BuildViolationSummary(scan.Result);
        var reasons = new List<string>();

        if (minScore.HasValue && scan.Result.Score < minScore.Value)
        {
            reasons.Add($"Score {scan.Result.Score} is below required minimum {minScore.Value}.");
        }

        if (maxCritical.HasValue && summary.Critical > maxCritical.Value)
        {
            reasons.Add($"Critical violation rules ({summary.Critical}) exceed maximum allowed ({maxCritical.Value}).");
        }

        if (maxSerious.HasValue && summary.Serious > maxSerious.Value)
        {
            reasons.Add($"Serious violation rules ({summary.Serious}) exceed maximum allowed ({maxSerious.Value}).");
        }

        return new CiPolicyResult
        {
            Passed = reasons.Count == 0,
            MinScore = minScore,
            MaxCritical = maxCritical,
            MaxSerious = maxSerious,
            Score = scan.Result.Score,
            CriticalCount = summary.Critical,
            SeriousCount = summary.Serious,
            FailureReasons = reasons
        };
    }

    public static void ValidateAuthConfig(ScanAuthConfig? auth, bool allowPrivateNetworks = false)
    {
        if (auth == null)
        {
            return;
        }

        var mode = AuthWallHelper.NormalizeAuthMode(auth.Type);
        switch (mode)
        {
            case null:
                return;

            case "form":
                if (string.IsNullOrWhiteSpace(auth.Username) || string.IsNullOrWhiteSpace(auth.Password))
                {
                    throw new ArgumentException("Form login authentication requires both a username/email and password.");
                }

                if (!string.IsNullOrWhiteSpace(auth.LoginUrl))
                {
                    var loginUrlValidation = UrlValidator.ValidateUrl(auth.LoginUrl, allowPrivateNetworks);
                    if (!loginUrlValidation.IsValid)
                    {
                        throw new ArgumentException($"Invalid login URL: {loginUrlValidation.ErrorMessage}");
                    }
                }
                return;

            case "bearer":
                if (string.IsNullOrWhiteSpace(auth.BearerToken))
                {
                    throw new ArgumentException("Bearer authentication requires a non-empty bearer token.");
                }
                return;

            case "cookie":
                if (string.IsNullOrWhiteSpace(auth.CookieHeader))
                {
                    throw new ArgumentException("Cookie authentication requires a non-empty cookie header string.");
                }
                return;

            case "storageState":
                if (string.IsNullOrWhiteSpace(auth.StorageStateJson))
                {
                    throw new ArgumentException("StorageState authentication requires non-empty Playwright storageState JSON.");
                }

                try
                {
                    using var doc = JsonDocument.Parse(auth.StorageStateJson);
                    if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        throw new ArgumentException("Playwright storageState must be a JSON object.");
                    }
                }
                catch (JsonException)
                {
                    throw new ArgumentException("Invalid Playwright storageState JSON.");
                }
                return;
        }
    }

    private static CiMetadata? NormalizeCiMetadata(CiMetadata? metadata)
    {
        if (metadata == null)
        {
            return null;
        }

        var hasAnyField = !string.IsNullOrWhiteSpace(metadata.Source)
            || !string.IsNullOrWhiteSpace(metadata.Repository)
            || !string.IsNullOrWhiteSpace(metadata.Branch)
            || metadata.PrNumber.HasValue
            || !string.IsNullOrWhiteSpace(metadata.CommitSha)
            || !string.IsNullOrWhiteSpace(metadata.CiKeyId)
            || !string.IsNullOrWhiteSpace(metadata.CiKeyName);

        if (!hasAnyField)
        {
            return null;
        }

        return new CiMetadata
        {
            Source = metadata.Source?.Trim(),
            Repository = metadata.Repository?.Trim(),
            Branch = metadata.Branch?.Trim(),
            PrNumber = metadata.PrNumber,
            CommitSha = metadata.CommitSha?.Trim(),
            CiKeyId = metadata.CiKeyId,
            CiKeyName = metadata.CiKeyName
        };
    }
}
