using Microsoft.Extensions.Caching.Memory;

namespace VeridexAda.Api.Services;

public class WidgetAccessCache
{
    private readonly IMemoryCache _cache;
    private long _version;

    public WidgetAccessCache(IMemoryCache cache)
    {
        _cache = cache;
    }

    public string BuildKey(string? siteKey, string hostname)
    {
        var ver = Interlocked.Read(ref _version);
        return $"widget_access_v{ver}::{siteKey ?? ""}::{hostname}";
    }

    public bool TryGet(string? siteKey, string hostname, out (bool Allowed, string? Reason) value)
    {
        return _cache.TryGetValue(BuildKey(siteKey, hostname), out value);
    }

    public void Set(string? siteKey, string hostname, (bool Allowed, string? Reason) value)
    {
        _cache.Set(BuildKey(siteKey, hostname), value, TimeSpan.FromSeconds(30));
    }

    public void InvalidateAll()
    {
        Interlocked.Increment(ref _version);
    }
}
