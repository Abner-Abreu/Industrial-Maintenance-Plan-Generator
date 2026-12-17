namespace IndustrialPlanGenerator.Tests.Domain.Telemetry;

using IndustrialPlanGenerator.Domain.Telemetry;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Tests for <see cref="SensorReading"/> data contract.
/// </summary>
public class SensorReadingTests
{
    /// <summary>
    /// All properties can be set and read correctly.
    /// </summary>
    [Fact]
    public void Properties_CanBeSetAndRead()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        var sensorId = Guid.CreateVersion7();
        var equipmentId = Guid.CreateVersion7();
        var lineId = Guid.CreateVersion7();
        var type = SensorType.Temperature;
        var value = 25.5;
        var timestamp = DateTime.UtcNow;

        // Act
        var reading = new SensorReading
        {
            Id = id,
            SensorId = sensorId,
            EquipmentId = equipmentId,
            LineId = lineId,
            Type = type,
            Value = value,
            Timestamp = timestamp
        };

        // Assert
        Assert.Equal(id, reading.Id);
        Assert.Equal(sensorId, reading.SensorId);
        Assert.Equal(equipmentId, reading.EquipmentId);
        Assert.Equal(lineId, reading.LineId);
        Assert.Equal(type, reading.Type);
        Assert.Equal(value, reading.Value);
        Assert.Equal(timestamp, reading.Timestamp);
    }
}