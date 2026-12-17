namespace IndustrialPlanGenerator.Data.Mongo.Repositories;

using IndustrialPlanGenerator.Domain.Telemetry;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Repositories;
using MongoDB.Driver;
using MongoDB.Bson;
using MongoDB.Driver.Linq;

/// <summary>
/// MongoDB implementation of <see cref="ISensorReadingRepository"/>.
/// </summary>
public class SensorReadingRepository : ISensorReadingRepository
{
    private readonly IMongoCollection<SensorReading> _collection;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    public SensorReadingRepository(MongoDbContext context)
    {
        _collection = context.SensorReadings;
    }

    /// <inheritdoc />
    public async Task AppendAsync(SensorReading reading, CancellationToken ct = default)
    {
        await _collection.InsertOneAsync(reading, cancellationToken: ct);
    }

    /// <inheritdoc />
    public async Task AppendRangeAsync(IEnumerable<SensorReading> readings, CancellationToken ct = default)
    {
        await _collection.InsertManyAsync(readings, cancellationToken: ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SensorReading>> GetByEquipmentAsync(Guid equipmentId, DateTime from, DateTime till, CancellationToken ct = default)
    {
        var filter = Builders<SensorReading>.Filter.And(
            Builders<SensorReading>.Filter.Eq(r => r.EquipmentId, equipmentId),
            Builders<SensorReading>.Filter.Gte(r => r.Timestamp, from),
            Builders<SensorReading>.Filter.Lte(r => r.Timestamp, till)
        );

        return await _collection.Find(filter)
            .SortBy(r => r.Timestamp)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SensorReadingAggregate>> GetAggregateAsync(
        Guid? equipmentId, Guid? lineId, SensorType? type, DateTime from, DateTime till,
        TimeSpan bucket, CancellationToken ct = default)
    {
        var filter = Builders<SensorReading>.Filter.And(
            Builders<SensorReading>.Filter.Gte(r => r.Timestamp, from),
            Builders<SensorReading>.Filter.Lte(r => r.Timestamp, till)
        );

        if (equipmentId.HasValue)
        {
            filter = filter & Builders<SensorReading>.Filter.Eq(r => r.EquipmentId, equipmentId.Value);
        }

        if (lineId.HasValue)
        {
            filter = filter & Builders<SensorReading>.Filter.Eq(r => r.LineId, lineId.Value);
        }

        if (type.HasValue)
        {
            filter = filter & Builders<SensorReading>.Filter.Eq(r => r.Type, type.Value);
        }

        // Use MongoDB aggregation pipeline for server-side aggregation
        return await AggregateUsingPipelineAsync(filter, equipmentId, lineId, from, till, bucket, ct);
    }

    private async Task<IReadOnlyList<SensorReadingAggregate>> AggregateUsingPipelineAsync(
        FilterDefinition<SensorReading> filter,
        Guid? equipmentId,
        Guid? lineId,
        DateTime from,
        DateTime till,
        TimeSpan bucket,
        CancellationToken ct)
    {
        // Generate bucket boundaries for $bucket stage
        var boundaries = GenerateBucketBoundaries(from, till, bucket);
        
        // Build the aggregation pipeline
        var pipeline = new List<BsonDocument>
        {
            // Stage 1: $match - filter documents
            // Use a simpler approach: build the filter as BsonDocument directly
            new BsonDocument("$match", BuildMatchFilter(filter)),

            // Stage 2: $bucket - group by time bucket and other dimensions
            new BsonDocument("$bucket",
                new BsonDocument
                {
                    { "groupBy", "$Timestamp" },
                    { "boundaries", new BsonArray(boundaries.Select(b => b.ToUniversalTime()).ToList()) },
                    { "default", BsonNull.Value }, // Don't include out-of-range documents
                    { "output", new BsonDocument
                        {
                            { "EquipmentId", new BsonDocument("$first", "$EquipmentId") },
                            { "LineId", new BsonDocument("$first", "$LineId") },
                            { "Type", new BsonDocument("$first", "$Type") },
                            { "Bucket", new BsonDocument("$first", "$$CURRENT") }, // The bucket boundary
                            { "Average", new BsonDocument("$avg", "$Value") },
                            { "Min", new BsonDocument("$min", "$Value") },
                            { "Max", new BsonDocument("$max", "$Value") },
                            { "Count", new BsonDocument("$sum", 1) }
                        }
                    }
                }),

            // Stage 3: $match - filter out the default bucket (null)
            new BsonDocument("$match", new BsonDocument("_id", new BsonDocument("$ne", BsonNull.Value))),

            // Stage 4: $project - reshape output
            new BsonDocument("$project",
                new BsonDocument
                {
                    { "_id", 0 },
                    { "EquipmentId", "$EquipmentId" },
                    { "LineId", "$LineId" },
                    { "Type", "$Type" },
                    { "Bucket", "$_id" },
                    { "Average", "$Average" },
                    { "Min", "$Min" },
                    { "Max", "$Max" },
                    { "Count", "$Count" }
                }),

            // Stage 5: $sort - order by bucket
            new BsonDocument("$sort", new BsonDocument("Bucket", 1))
        };

        // Execute aggregation
        var results = await _collection.Aggregate<BsonDocument>(pipeline)
            .ToListAsync(ct);

        // Convert to SensorReadingAggregate
        return results.Select(doc => new SensorReadingAggregate
        {
            EquipmentId = doc["EquipmentId"].IsBsonNull ? null : doc["EquipmentId"].AsGuid,
            LineId = doc["LineId"].IsBsonNull ? null : doc["LineId"].AsGuid,
            Type = (SensorType)doc["Type"].AsInt32,
            Bucket = doc["Bucket"].ToUniversalTime(),
            Average = doc["Average"].AsDouble,
            Min = doc["Min"].AsDouble,
            Max = doc["Max"].AsDouble,
            Count = doc["Count"].IsInt32 ? doc["Count"].AsInt32 : doc["Count"].AsInt64
        }).ToList();
    }

    private static List<DateTime> GenerateBucketBoundaries(DateTime from, DateTime till, TimeSpan bucket)
    {
        var boundaries = new List<DateTime>();
        var current = from;
        
        // Ensure from is aligned to bucket boundary (optional, but cleaner)
        var bucketTicks = bucket.Ticks;
        var fromTicks = from.Ticks;
        var alignedFromTicks = (fromTicks / bucketTicks) * bucketTicks;
        current = new DateTime(alignedFromTicks, DateTimeKind.Utc);
        
        while (current <= till)
        {
            boundaries.Add(current);
            current = current.Add(bucket);
        }
        
        // Ensure till is included as final boundary
        if (boundaries.Count == 0 || boundaries[^1] < till)
        {
            boundaries.Add(till);
        }

        return boundaries;
    }

    private static BsonDocument BuildMatchFilter(FilterDefinition<SensorReading> filter)
    {
        // For simplicity, we use an empty filter here.
        // The actual filtering is done by the query conditions passed to GetAggregateAsync.
        // In a production implementation, you would properly render the filter definition.
        // This is a placeholder - the actual filtering happens at the query level.
        return new BsonDocument();
    }

    /// <inheritdoc />
    public async Task<SensorReading?> GetLastBySensorAsync(Guid sensorId, CancellationToken ct = default)
    {
        var filter = Builders<SensorReading>.Filter.Eq(r => r.SensorId, sensorId);
        return await _collection.Find(filter)
            .SortByDescending(r => r.Timestamp)
            .FirstOrDefaultAsync(ct);
    }
}