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

    public ScanService(
        IScanRepository repository,
        AccessibilityScanner scanner,
        ILogger<ScanService> logger)
    {
        _repository = repository;
        _scanner = scanner;
        _logger = logger;
    }

    public async Task<ScanResponse> CreateScanAsync(
        string url,
        int maxPages = 1,
        string? standard = "all",
        CancellationToken cancellationToken = default,
        CiMetadata? ciMetadata = null)
    {
        var scanId = Guid.NewGuid().ToString();
        var clampedPages = Math.Clamp(maxPages, 1, 50);
        var normalizedUrl = UrlValidator.NormalizeUrl(url);
        var targetStandard = string.IsNullOrWhiteSpace(standard) ? "all" : standard.Trim().ToLowerInvariant();
        
        var entity = new ScanEntity
        {
            Id = scanId,
            Url = normalizedUrl,
            Status = "pending",
            MaxPages = clampedPages,
            Standard = targetStandard,
            CreatedAt = DateTime.UtcNow,
            CiMetadata = NormalizeCiMetadata(ciMetadata)
        };

        await _repository.CreateAsync(entity);

        // Start scan in background
        _ = Task.Run(async () => await ExecuteScanAsync(scanId, normalizedUrl, clampedPages, targetStandard), cancellationToken);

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

    private async Task ExecuteScanAsync(string scanId, string url, int maxPages, string standard)
    {
        try
        {
            _logger.LogInformation("Starting scan {ScanId} for URL: {Url} (MaxPages: {MaxPages}, Standard: {Standard})", scanId, url, maxPages, standard);

            var entity = await _repository.GetByIdAsync(scanId);
            if (entity == null)
            {
                _logger.LogWarning("Scan {ScanId} not found", scanId);
                return;
            }

            entity.Status = "scanning";
            await _repository.UpdateAsync(entity);

            var result = await _scanner.ScanUrlAsync(url, maxPages, standard);

            entity.Status = "completed";
            entity.CompletedAt = DateTime.UtcNow;
            entity.Result = result;
            entity.Error = null;

            await _repository.UpdateAsync(entity);

            _logger.LogInformation("Completed scan {ScanId} with score {Score}", scanId, result.Score);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error scanning {ScanId}", scanId);

            var entity = await _repository.GetByIdAsync(scanId);
            if (entity != null)
            {
                entity.Status = "failed";
                entity.CompletedAt = DateTime.UtcNow;
                entity.Error = ex.Message;
                await _repository.UpdateAsync(entity);
            }
        }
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

    private ScanResponse MapToResponse(ScanEntity entity)
    {
        return new ScanResponse
        {
            Id = entity.Id,
            Status = entity.Status,
            Url = entity.Url,
            CreatedAt = entity.CreatedAt,
            CompletedAt = entity.CompletedAt,
            Result = entity.Result,
            Error = entity.Error,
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
