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
        string? userId = null,
        string? userEmail = null,
        CancellationToken cancellationToken = default)
    {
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
            CreatedAt = DateTime.UtcNow
        };

        await _repository.CreateAsync(entity);

        // Start scan in background
        _ = Task.Run(async () => await ExecuteScanAsync(scanId, normalizedUrl, clampedPages, targetStandard), cancellationToken);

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
            Error = entity.Error
        };
    }
}
