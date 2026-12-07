using MongoDB.Driver;

namespace VeridexAda.Api.Storage;

public class MongoUserRepository : IUserRepository
{
    private readonly IMongoCollection<UserEntity> _collection;
    private readonly ILogger<MongoUserRepository>? _logger;
    private int _indexesEnsured;

    static MongoUserRepository()
    {
        MongoSerialization.EnsureRegistered();
    }

    public MongoUserRepository(
        string connectionString,
        string databaseName = "ada_tool_veridex",
        ILogger<MongoUserRepository>? logger = null)
    {
        _logger = logger;

        var settings = MongoClientSettings.FromConnectionString(connectionString);
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(10);
        settings.ConnectTimeout = TimeSpan.FromSeconds(10);

        var client = new MongoClient(settings);
        _collection = client.GetDatabase(databaseName).GetCollection<UserEntity>("users");
    }

    public async Task EnsureIndexesAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _indexesEnsured, 1) == 1)
        {
            return;
        }

        try
        {
            var emailIdx = new CreateIndexModel<UserEntity>(
                Builders<UserEntity>.IndexKeys.Ascending(x => x.Email),
                new CreateIndexOptions { Unique = true });

            var widgetKeyIdx = new CreateIndexModel<UserEntity>(
                Builders<UserEntity>.IndexKeys.Ascending(x => x.WidgetKey),
                new CreateIndexOptions { Unique = true });

            var refreshIdx = new CreateIndexModel<UserEntity>(
                Builders<UserEntity>.IndexKeys.Ascending("refreshTokens.tokenHash"));

            await _collection.Indexes.CreateManyAsync(
                new[] { emailIdx, widgetKeyIdx, refreshIdx },
                cancellationToken);
        }
        catch (Exception ex)
        {
            Interlocked.Exchange(ref _indexesEnsured, 0);
            _logger?.LogWarning(ex, "Deferred MongoDB user index creation.");
        }
    }

    public async Task<UserEntity?> GetByIdAsync(string id)
    {
        return await _collection.Find(Builders<UserEntity>.Filter.Eq(x => x.Id, id)).FirstOrDefaultAsync();
    }

    public async Task<UserEntity?> GetByEmailAsync(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return await _collection.Find(Builders<UserEntity>.Filter.Eq(x => x.Email, normalized)).FirstOrDefaultAsync();
    }

    public async Task<UserEntity?> GetByWidgetKeyAsync(string widgetKey)
    {
        return await _collection.Find(Builders<UserEntity>.Filter.Eq(x => x.WidgetKey, widgetKey)).FirstOrDefaultAsync();
    }

    public async Task<UserEntity?> GetByRefreshTokenHashAsync(string tokenHash)
    {
        var filter = Builders<UserEntity>.Filter.ElemMatch(
            x => x.RefreshTokens,
            r => r.TokenHash == tokenHash);
        return await _collection.Find(filter).FirstOrDefaultAsync();
    }

    public async Task<List<UserEntity>> GetAllAsync()
    {
        return await _collection
            .Find(Builders<UserEntity>.Filter.Empty)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<long> CountAsync()
    {
        return await _collection.CountDocumentsAsync(Builders<UserEntity>.Filter.Empty);
    }

    public async Task<bool> AnyAdminExistsAsync()
    {
        var count = await _collection.CountDocumentsAsync(
            Builders<UserEntity>.Filter.Eq(x => x.Role, "admin"));
        return count > 0;
    }

    public async Task<UserEntity> CreateAsync(UserEntity user)
    {
        await EnsureIndexesAsync();
        await _collection.InsertOneAsync(user);
        return user;
    }

    public async Task UpdateAsync(UserEntity user)
    {
        await _collection.ReplaceOneAsync(
            Builders<UserEntity>.Filter.Eq(x => x.Id, user.Id),
            user,
            new ReplaceOptions { IsUpsert = false });
    }
}
