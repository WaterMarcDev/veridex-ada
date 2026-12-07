namespace VeridexAda.Api.Storage;

public interface IScanRepository
{
    Task<ScanEntity> CreateAsync(ScanEntity scan);
    Task<ScanEntity?> GetByIdAsync(string id);
    Task<List<ScanEntity>> GetAllAsync(int limit = 100);
    Task<List<ScanEntity>> GetByUserAsync(string userId, int limit = 100);
    Task UpdateAsync(ScanEntity scan);
    Task DeleteAsync(string id);
    Task DeleteAllAsync();
    Task DeleteAllByUserAsync(string userId);
}
