using System.Text.Json;
using System.Text.Json.Serialization;

namespace VeridexAda.Api.Storage;

/// <summary>
/// JSON file-backed repository for CI API keys stored in a dedicated subdirectory
/// so scan JSON enumeration does not read key files.
/// </summary>
public class FileCiKeyRepository : ICiKeyRepository
{
    private readonly string _keysDirectory;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    public FileCiKeyRepository(string dataDirectory)
    {
        _keysDirectory = Path.Combine(dataDirectory, "ci_keys");
        if (!Directory.Exists(_keysDirectory))
        {
            Directory.CreateDirectory(_keysDirectory);
        }

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
    }

    public async Task<CiKeyEntity> CreateAsync(CiKeyEntity entity)
    {
        await _fileLock.WaitAsync();
        try
        {
            var json = JsonSerializer.Serialize(entity, _jsonOptions);
            await File.WriteAllTextAsync(GetFilePath(entity.Id), json);
            return entity;
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task<CiKeyEntity?> GetByIdAsync(string id)
    {
        var path = GetFilePath(id);
        if (!File.Exists(path))
        {
            return null;
        }

        await _fileLock.WaitAsync();
        try
        {
            var json = await File.ReadAllTextAsync(path);
            return JsonSerializer.Deserialize<CiKeyEntity>(json, _jsonOptions);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task<CiKeyEntity?> GetByKeyHashAsync(string keyHash)
    {
        var keys = await GetAllAsync();
        return keys.FirstOrDefault(k =>
            string.Equals(k.KeyHash, keyHash, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<List<CiKeyEntity>> GetAllAsync()
    {
        await _fileLock.WaitAsync();
        try
        {
            var result = new List<CiKeyEntity>();
            foreach (var file in Directory.GetFiles(_keysDirectory, "*.json"))
            {
                try
                {
                    var json = await File.ReadAllTextAsync(file);
                    var key = JsonSerializer.Deserialize<CiKeyEntity>(json, _jsonOptions);
                    if (key != null)
                    {
                        result.Add(key);
                    }
                }
                catch
                {
                    // Skip malformed key file
                }
            }

            return result.OrderByDescending(k => k.CreatedAt).ToList();
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task UpdateAsync(CiKeyEntity entity)
    {
        await _fileLock.WaitAsync();
        try
        {
            var json = JsonSerializer.Serialize(entity, _jsonOptions);
            await File.WriteAllTextAsync(GetFilePath(entity.Id), json);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    private string GetFilePath(string id)
    {
        var safeId = Path.GetFileName(id);
        return Path.Combine(_keysDirectory, $"{safeId}.json");
    }
}
