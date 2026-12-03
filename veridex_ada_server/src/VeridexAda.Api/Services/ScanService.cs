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
        _ = Task.Run(async () => await ExecuteScanAsync(entity));

        return MapToResponse(entity);
    }

    private async Task ExecuteScanAsync(ScanEntity entity)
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
                progressReporter);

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
            Progress = liveProgress
        };
    }
}
