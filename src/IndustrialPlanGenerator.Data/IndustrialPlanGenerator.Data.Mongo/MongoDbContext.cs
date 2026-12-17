namespace IndustrialPlanGenerator.Data.Mongo;

using IndustrialPlanGenerator.Domain.Telemetry;
using MongoDB.Driver;

/// <summary>
/// MongoDB database context for telemetry data.
/// </summary>
public class MongoDbContext
{
    /// <summary>
    /// Gets the sensor readings collection.
    /// </summary>
    public IMongoCollection<SensorReading> SensorReadings => _database.GetCollection<SensorReading>("sensor_readings");

    /// <summary>
    /// Gets the equipment statuses collection (RNF-03).
    /// </summary>
    public IMongoCollection<EquipmentStatus> EquipmentStatuses => _database.GetCollection<EquipmentStatus>("equipment_statuses");
    
    private readonly IMongoDatabase _database;

    /// <summary>
    /// Initializes a new instance.
    /// </summary>
    /// <param name="client">MongoDB client.</param>
    /// <param name="databaseName">Database name.</param>
    public MongoDbContext(IMongoClient client, string databaseName)
    {
        _database = client.GetDatabase(databaseName);
    }
}