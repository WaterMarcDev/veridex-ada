using System.Collections.Concurrent;
using VeridexAda.Api.Contracts;

namespace VeridexAda.Api.Services;

/// <summary>
/// Thread-safe in-memory store for live scan progress updates so polling
/// avoids excessive MongoDB writes during active single/multi-page audits.
/// </summary>
public class ScanProgressTracker
{
    private readonly ConcurrentDictionary<string, ScanProgress> _progress = new(StringComparer.Ordinal);

    public void Set(string scanId, ScanProgress update)
    {
        _progress.AddOrUpdate(
            scanId,
            update,
            (_, existing) => update with
            {
                Percent = Math.Clamp(Math.Max(existing.Percent, update.Percent), 0, 100),
                PagesCompleted = Math.Max(existing.PagesCompleted, update.PagesCompleted),
                PagesDiscovered = Math.Max(existing.PagesDiscovered, update.PagesDiscovered),
                UpdatedAt = DateTime.UtcNow
            });
    }

    public ScanProgress? Get(string scanId)
    {
        return _progress.TryGetValue(scanId, out var progress) ? progress : null;
    }

    public void Remove(string scanId)
    {
        _progress.TryRemove(scanId, out _);
    }
}
