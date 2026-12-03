namespace VeridexAda.Api.Storage;

public interface IUserRepository
{
    Task<UserEntity?> GetByIdAsync(string id);
    Task<UserEntity?> GetByEmailAsync(string email);
    Task<UserEntity?> GetByWidgetKeyAsync(string widgetKey);
    Task<UserEntity?> GetByRefreshTokenHashAsync(string tokenHash);
    Task<List<UserEntity>> GetAllAsync();
    Task<long> CountAsync();
    Task<bool> AnyAdminExistsAsync();
    Task<UserEntity> CreateAsync(UserEntity user);
    Task UpdateAsync(UserEntity user);
}
