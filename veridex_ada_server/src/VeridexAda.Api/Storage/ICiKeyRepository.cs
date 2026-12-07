namespace VeridexAda.Api.Storage;

public interface ICiKeyRepository
{
    Task<CiKeyEntity> CreateAsync(CiKeyEntity entity);
    Task<CiKeyEntity?> GetByIdAsync(string id);
    Task<CiKeyEntity?> GetByKeyHashAsync(string keyHash);
    Task<List<CiKeyEntity>> GetAllAsync();
    Task UpdateAsync(CiKeyEntity entity);
}
