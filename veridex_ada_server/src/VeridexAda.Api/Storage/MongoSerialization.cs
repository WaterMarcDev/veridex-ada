using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.IdGenerators;
using MongoDB.Bson.Serialization.Serializers;

namespace VeridexAda.Api.Storage;

internal static class MongoSerialization
{
    private static int _initialized;

    public static void EnsureRegistered()
    {
        if (Interlocked.Exchange(ref _initialized, 1) == 1)
        {
            return;
        }

        var pack = new ConventionPack
        {
            new CamelCaseElementNameConvention(),
            new IgnoreIfNullConvention(true),
            new IgnoreExtraElementsConvention(true)
        };

        ConventionRegistry.Register("VeridexAdaConventions", pack, t =>
            t.Namespace != null && t.Namespace.StartsWith("VeridexAda.Api", StringComparison.Ordinal));

        RegisterStringId<ScanEntity>();
        RegisterStringId<UserEntity>();
        RegisterStringId<WidgetSiteEntity>();
        RegisterStringId<BlockedDomainEntity>();
        RegisterStringId<WidgetDailyMetricEntity>();
        RegisterStringId<CiKeyEntity>();
    }

    private static void RegisterStringId<T>()
    {
        if (!BsonClassMap.IsClassMapRegistered(typeof(T)))
        {
            BsonClassMap.RegisterClassMap<T>(cm =>
            {
                cm.AutoMap();
                cm.MapIdMember(cm.ClassType.GetProperty("Id")!)
                    .SetIdGenerator(StringObjectIdGenerator.Instance)
                    .SetSerializer(new StringSerializer(BsonType.String));
            });
        }
    }
}
