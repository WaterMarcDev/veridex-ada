using System.Text.Json;
using System.Text.Json.Serialization;

namespace VeridexAda.Api.Storage;

public class FileScanRepository : IScanRepository
{
    private readonly string _dataDirectory;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    public FileScanRepository(string dataDirectory)
    {
        _dataDirectory = dataDirectory;
        
        if (!Directory.Exists(_dataDirectory))
        {
            Directory.CreateDirectory(_dataDirectory);
        }

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
    }

    public async Task<ScanEntity> CreateAsync(ScanEntity scan)
    {
        var filePath = GetFilePath(scan.Id);
        
        await _fileLock.WaitAsync();
        try
        {
            var json = JsonSerializer.Serialize(scan, _jsonOptions);
            await File.WriteAllTextAsync(filePath, json);
            return scan;
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task<ScanEntity?> GetByIdAsync(string id)
    {
        var filePath = GetFilePath(id);
        
        if (!File.Exists(filePath))
        {
            return null;
        }

        await _fileLock.WaitAsync();
        try
        {
            var json = await File.ReadAllTextAsync(filePath);
            return JsonSerializer.Deserialize<ScanEntity>(json, _jsonOptions);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task<List<ScanEntity>> GetAllAsync(int limit = 100)
    {
        await _fileLock.WaitAsync();
        try
        {
            var files = Directory.GetFiles(_dataDirectory, "*.json")
                .OrderByDescending(f => File.GetLastWriteTimeUtc(f))
                .Take(limit)
                .ToList();

            var scans = new List<ScanEntity>();

            foreach (var file in files)
            {
                try
                {
                    var json = await File.ReadAllTextAsync(file);
                    var scan = JsonSerializer.Deserialize<ScanEntity>(json, _jsonOptions);
                    if (scan != null)
                    {
                        scans.Add(scan);
                    }
                }
                catch
                {
                    // Skip corrupted files
                }
            }

            return scans;
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task<List<ScanEntity>> GetByUserAsync(string userId, int limit = 100)
    {
        var all = await GetAllAsync(1000);
        return all.Where(s => s.UserId == userId).Take(limit).ToList();
    }

    public async Task UpdateAsync(ScanEntity scan)
    {
        var filePath = GetFilePath(scan.Id);
        
        await _fileLock.WaitAsync();
        try
        {
            var json = JsonSerializer.Serialize(scan, _jsonOptions);
            await File.WriteAllTextAsync(filePath, json);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task DeleteAsync(string id)
    {
        var filePath = GetFilePath(id);
        
        await _fileLock.WaitAsync();
        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task DeleteAllAsync()
    {
        await _fileLock.WaitAsync();
        try
        {
            var files = Directory.GetFiles(_dataDirectory, "*.json");
            foreach (var file in files)
            {
                File.Delete(file);
            }
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task DeleteAllByUserAsync(string userId)
    {
        var userScans = await GetByUserAsync(userId, 1000);
        foreach (var scan in userScans)
        {
            await DeleteAsync(scan.Id);
        }
    }

    private string GetFilePath(string id)
    {
        // Sanitize ID to prevent directory traversal
        var sanitizedId = string.Concat(id.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'));
        return Path.Combine(_dataDirectory, $"{sanitizedId}.json");
    }
}
