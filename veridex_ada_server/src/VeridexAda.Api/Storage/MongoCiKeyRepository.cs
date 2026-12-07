using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.IdGenerators;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace VeridexAda.Api.Storage;

/// <summary>
/// MongoDB repository for persistent CI/CD API keys.
/// </summary>
public class MongoCiKeyRepository : ICiKeyRepository
{
    private readonly IMongoCollection<CiKeyEntity> _collection;
    private readonly ILogger<MongoCiKeyRepository>? _logger;
    private int _indexesEnsured;

    static MongoCiKeyRepository()
    {
        var pack = new ConventionPack
        {
            new CamelCaseElementNameConvention(),
            new IgnoreIfNullConvention(true),
            new IgnoreExtraElementsConvention(true)
        };
        ConventionRegistry.Register("VeridexAdaCiConventions", pack, t =>
            t.Namespace != null && t.Namespace.StartsWith("VeridexAda.Api", StringComparison.Ordinal));

        if (!BsonClassMap.IsClassMapRegistered(typeof(CiKeyEntity)))
        {
            BsonClassMap.RegisterClassMap<CiKeyEntity>(cm =>
            {
                cm.AutoMap();
                cm.MapIdMember(c => c.Id)
                    .SetIdGenerator(StringObjectIdGenerator.Instance)
                    .SetSerializer(new StringSerializer(BsonType.String));
            });
        }
    }

    public MongoCiKeyRepository(
        string connectionString,
        string databaseName = "ada_tool_veridex",
        string collectionName = "ci_keys",
        ILogger<MongoCiKeyRepository>? logger = null)
    {
        _logger = logger;
        var settings = MongoClientSettings.FromConnectionString(connectionString);
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(10);
        settings.ConnectTimeout = TimeSpan.FromSeconds(10);

        var client = new MongoClient(settings);
        var database = client.GetDatabase(databaseName);
        _collection = database.GetCollection<CiKeyEntity>(collectionName);
    }

    public async Task EnsureIndexesAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _indexesEnsured, 1) == 1)
        {
            return;
        }

        try
        {
            var hashIndex = new CreateIndexModel<CiKeyEntity>(
                Builders<CiKeyEntity>.IndexKeys.Ascending(x => x.KeyHash),
                new CreateIndexOptions { Unique = true });
            var activeIndex = new CreateIndexModel<CiKeyEntity>(
                Builders<CiKeyEntity>.IndexKeys.Ascending(x => x.IsActive));

            await _collection.Indexes.CreateManyAsync(
                new[] { hashIndex, activeIndex },
                cancellationToken);
        }
        catch (Exception ex)
        {
            Interlocked.Exchange(ref _indexesEnsured, 0);
            _logger?.LogWarning(ex, "Deferred MongoDB CI key index creation; will retry on subsequent operation.");
        }
    }

    public async Task<CiKeyEntity> CreateAsync(CiKeyEntity entity)
    {
        await EnsureIndexesAsync();
        await _collection.InsertOneAsync(entity);
        return entity;
    }

    public async Task<CiKeyEntity?> GetByIdAsync(string id)
    {
        await EnsureIndexesAsync();
        return await _collection.Find(x => x.Id == id).FirstOrDefaultAsync();
    }

    public async Task<CiKeyEntity?> GetByKeyHashAsync(string keyHash)
    {
        await EnsureIndexesAsync();
        return await _collection.Find(x => x.KeyHash == keyHash).FirstOrDefaultAsync();
    }

    public async Task<List<CiKeyEntity>> GetAllAsync()
    {
        await EnsureIndexesAsync();
        return await _collection
            .Find(Builders<CiKeyEntity>.Filter.Empty)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task UpdateAsync(CiKeyEntity entity)
    {
        await EnsureIndexesAsync();
        await _collection.ReplaceOneAsync(
            x => x.Id == entity.Id,
            entity,
            new ReplaceOptions { IsUpsert = true });
    }
}
