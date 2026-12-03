using System.Collections.Concurrent;

namespace VeridexAda.Api.Storage;

public class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<string, UserEntity> _users = new();

    public Task<UserEntity?> GetByIdAsync(string id)
    {
        _users.TryGetValue(id, out var user);
        return Task.FromResult(user);
    }

    public Task<UserEntity?> GetByEmailAsync(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = _users.Values.FirstOrDefault(u => u.Email == normalized);
        return Task.FromResult(user);
    }

    public Task<UserEntity?> GetByWidgetKeyAsync(string widgetKey)
    {
        var user = _users.Values.FirstOrDefault(u => u.WidgetKey == widgetKey);
        return Task.FromResult(user);
    }

    public Task<UserEntity?> GetByRefreshTokenHashAsync(string tokenHash)
    {
        var user = _users.Values.FirstOrDefault(u =>
            u.RefreshTokens.Any(r => r.TokenHash == tokenHash));
        return Task.FromResult(user);
    }

    public Task<List<UserEntity>> GetAllAsync()
    {
        return Task.FromResult(_users.Values.OrderByDescending(u => u.CreatedAt).ToList());
    }

    public Task<long> CountAsync()
    {
        return Task.FromResult((long)_users.Count);
    }

    public Task<bool> AnyAdminExistsAsync()
    {
        return Task.FromResult(_users.Values.Any(u => u.Role == "admin"));
    }

    public Task<UserEntity> CreateAsync(UserEntity user)
    {
        _users[user.Id] = user;
        return Task.FromResult(user);
    }

    public Task UpdateAsync(UserEntity user)
    {
        _users[user.Id] = user;
        return Task.CompletedTask;
    }
}
