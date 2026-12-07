using System.Security.Cryptography;
using System.Text;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Storage;

namespace VeridexAda.Api.Services;

/// <summary>
/// Manages issuance, rotation, revocation, and constant-hash lookup of CI/CD API keys.
/// </summary>
public class CiKeyService
{
    public const string KeyPrefixToken = "vk_ci_";
    private readonly ICiKeyRepository _repository;

    public CiKeyService(ICiKeyRepository repository)
    {
        _repository = repository;
    }

    public async Task<CreateCiKeyResponse> CreateKeyAsync(string name, string? createdBy = null)
    {
        var trimmedName = name.Trim();
        if (string.IsNullOrWhiteSpace(trimmedName))
        {
            throw new ArgumentException("Key name is required.", nameof(name));
        }

        var rawKey = GeneratePlaintextKey();
        var entity = new CiKeyEntity
        {
            Id = Guid.NewGuid().ToString(),
            Name = trimmedName,
            KeyPrefix = BuildDisplayPrefix(rawKey),
            KeyHash = ComputeSha256Hex(rawKey),
            CreatedBy = string.IsNullOrWhiteSpace(createdBy) ? null : createdBy.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.CreateAsync(entity);

        return new CreateCiKeyResponse
        {
            Key = MapSummary(entity),
            ApiKey = rawKey,
            Notice = "Store this API key securely now. Plaintext keys cannot be retrieved later; rotating or revoking this key immediately invalidates it."
        };
    }

    /// <summary>
    /// Immediately revokes the existing key and issues a replacement key carrying over its name and creator.
    /// </summary>
    public async Task<CreateCiKeyResponse?> RotateKeyAsync(string id, string? rotatedBy = null)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing == null)
        {
            return null;
        }

        if (existing.IsActive)
        {
            existing.IsActive = false;
            existing.RevokedAt = DateTime.UtcNow;
            await _repository.UpdateAsync(existing);
        }

        var owner = string.IsNullOrWhiteSpace(rotatedBy) ? existing.CreatedBy : rotatedBy.Trim();
        return await CreateKeyAsync(existing.Name, owner);
    }

    public async Task<bool> RevokeKeyAsync(string id)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing == null)
        {
            return false;
        }

        if (existing.IsActive)
        {
            existing.IsActive = false;
            existing.RevokedAt = DateTime.UtcNow;
            await _repository.UpdateAsync(existing);
        }

        return true;
    }

    public async Task<List<CiKeySummary>> ListKeysAsync()
    {
        var entities = await _repository.GetAllAsync();
        return entities.Select(MapSummary).ToList();
    }

    public async Task<CiKeyEntity?> ValidateKeyAsync(string? rawKey)
    {
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            return null;
        }

        var trimmed = rawKey.Trim();
        if (!trimmed.StartsWith(KeyPrefixToken, StringComparison.Ordinal))
        {
            return null;
        }

        var hash = ComputeSha256Hex(trimmed);
        var entity = await _repository.GetByKeyHashAsync(hash);
        if (entity == null || !entity.IsActive)
        {
            return null;
        }

        entity.LastUsedAt = DateTime.UtcNow;
        await _repository.UpdateAsync(entity);
        return entity;
    }

    public static string ComputeSha256Hex(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexStringLower(bytes);
    }

    private static string GeneratePlaintextKey()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(20);
        return $"{KeyPrefixToken}{Convert.ToHexStringLower(randomBytes)}";
    }

    private static string BuildDisplayPrefix(string rawKey)
    {
        var length = Math.Min(14, rawKey.Length);
        return $"{rawKey[..length]}...";
    }

    public static CiKeySummary MapSummary(CiKeyEntity entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        KeyPrefix = entity.KeyPrefix,
        CreatedBy = entity.CreatedBy,
        IsActive = entity.IsActive,
        CreatedAt = entity.CreatedAt,
        LastUsedAt = entity.LastUsedAt,
        RevokedAt = entity.RevokedAt
    };
}
