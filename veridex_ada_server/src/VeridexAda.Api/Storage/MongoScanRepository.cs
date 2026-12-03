using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.IdGenerators;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace VeridexAda.Api.Storage;

public class MongoScanRepository : IScanRepository
{
    private readonly IMongoCollection<ScanEntity> _collection;
    private readonly ILogger<MongoScanRepository>? _logger;
    private int _indexesEnsured;

    static MongoScanRepository()
    {
        var pack = new ConventionPack
        {
            new CamelCaseElementNameConvention(),
            new IgnoreIfNullConvention(true),
            new IgnoreExtraElementsConvention(true)
        };
        ConventionRegistry.Register("VeridexAdaConventions", pack, t =>
            t.Namespace != null && t.Namespace.StartsWith("VeridexAda.Api", StringComparison.Ordinal));

        if (!BsonClassMap.IsClassMapRegistered(typeof(ScanEntity)))
        {
            BsonClassMap.RegisterClassMap<ScanEntity>(cm =>
            {
                cm.AutoMap();
                cm.MapIdMember(c => c.Id)
                    .SetIdGenerator(StringObjectIdGenerator.Instance)
                    .SetSerializer(new StringSerializer(BsonType.String));
            });
        }
    }

    public MongoScanRepository(
        string connectionString,
        string databaseName = "ada_tool_veridex",
        string collectionName = "scans",
        ILogger<MongoScanRepository>? logger = null)
    {
        _logger = logger;

        var settings = MongoClientSettings.FromConnectionString(connectionString);
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(10);
        settings.ConnectTimeout = TimeSpan.FromSeconds(10);

        var client = new MongoClient(settings);
        var database = client.GetDatabase(databaseName);
        _collection = database.GetCollection<ScanEntity>(collectionName);
    }

    public MongoScanRepository(IMongoCollection<ScanEntity> collection, ILogger<MongoScanRepository>? logger = null)
    {
        _collection = collection;
        _logger = logger;
    }

    public async Task EnsureIndexesAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _indexesEnsured, 1) == 1)
        {
            return;
        }

        try
        {
            var createdAtIndex = new CreateIndexModel<ScanEntity>(
                Builders<ScanEntity>.IndexKeys.Descending(x => x.CreatedAt));
            var statusIndex = new CreateIndexModel<ScanEntity>(
                Builders<ScanEntity>.IndexKeys.Ascending(x => x.Status));

            await _collection.Indexes.CreateManyAsync(
                new[] { createdAtIndex, statusIndex },
                cancellationToken);
        }
        catch (Exception ex)
        {
            Interlocked.Exchange(ref _indexesEnsured, 0);
            _logger?.LogWarning(ex, "Deferred MongoDB index creation; will retry on subsequent operation.");
        }
    }

    public async Task<int> ImportLegacyJsonFilesAsync(string dataDirectory, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(dataDirectory))
        {
            return 0;
        }

        var jsonFiles = Directory.GetFiles(dataDirectory, "*.json");
        if (jsonFiles.Length == 0)
        {
            return 0;
        }

        var existingCount = await _collection.EstimatedDocumentCountAsync(cancellationToken: cancellationToken);
        if (existingCount > 0)
        {
            return 0;
        }

        var jsonOptions = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
        };

        var imported = 0;
        foreach (var file in jsonFiles)
        {
            try
            {
                var content = await File.ReadAllTextAsync(file, cancellationToken);
                var scan = System.Text.Json.JsonSerializer.Deserialize<ScanEntity>(content, jsonOptions);
                if (scan != null && !string.IsNullOrWhiteSpace(scan.Id))
                {
                    await _collection.ReplaceOneAsync(
                        Builders<ScanEntity>.Filter.Eq(x => x.Id, scan.Id),
                        scan,
                        new ReplaceOptions { IsUpsert = true },
                        cancellationToken);
                    imported++;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Skipped legacy JSON file during MongoDB migration: {File}", file);
            }
        }

        if (imported > 0)
        {
            _logger?.LogInformation("Migrated {Count} legacy JSON audit record(s) into MongoDB.", imported);
        }

        return imported;
    }

    public async Task<ScanEntity> CreateAsync(ScanEntity scan)
    {
        await EnsureIndexesAsync();
        await _collection.InsertOneAsync(scan);
        return scan;
    }

    public async Task<ScanEntity?> GetByIdAsync(string id)
    {
        var filter = Builders<ScanEntity>.Filter.Eq(x => x.Id, id);
        return await _collection.Find(filter).FirstOrDefaultAsync();
    }

    public async Task<List<ScanEntity>> GetAllAsync(int limit = 100)
    {
        return await _collection
            .Find(Builders<ScanEntity>.Filter.Empty)
            .SortByDescending(x => x.CreatedAt)
            .Limit(limit)
            .ToListAsync();
    }

    public async Task UpdateAsync(ScanEntity scan)
    {
        var filter = Builders<ScanEntity>.Filter.Eq(x => x.Id, scan.Id);
        await _collection.ReplaceOneAsync(filter, scan, new ReplaceOptions { IsUpsert = true });
    }

    public async Task DeleteAsync(string id)
    {
        var filter = Builders<ScanEntity>.Filter.Eq(x => x.Id, id);
        await _collection.DeleteOneAsync(filter);
    }

    public async Task DeleteAllAsync()
    {
        await _collection.DeleteManyAsync(Builders<ScanEntity>.Filter.Empty);
    }
}
