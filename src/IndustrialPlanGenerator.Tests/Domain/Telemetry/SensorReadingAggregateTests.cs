namespace IndustrialPlanGenerator.Tests.Domain.Telemetry;

using IndustrialPlanGenerator.Domain.Telemetry;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Tests for <see cref="SensorReadingAggregate"/> data contract.
/// </summary>
public class SensorReadingAggregateTests
{
    /// <summary>
    /// All properties can be set and read correctly.
    /// </summary>
    [Fact]
    public void Properties_CanBeSetAndRead()
    {
        // Arrange
        var equipmentId = Guid.CreateVersion7();
        var lineId = Guid.CreateVersion7();
        var type = SensorType.Vibration;
        var bucket = DateTime.UtcNow;
        var average = 10.5;
        var min = 5.0;
        var max = 15.0;
        var count = 100L;

        // Act
        var aggregate = new SensorReadingAggregate
        {
            EquipmentId = equipmentId,
            LineId = lineId,
            Type = type,
            Bucket = bucket,
            Average = average,
            Min = min,
            Max = max,
            Count = count
        };

        // Assert
        Assert.Equal(equipmentId, aggregate.EquipmentId);
        Assert.Equal(lineId, aggregate.LineId);
        Assert.Equal(type, aggregate.Type);
        Assert.Equal(bucket, aggregate.Bucket);
        Assert.Equal(average, aggregate.Average);
        Assert.Equal(min, aggregate.Min);
        Assert.Equal(max, aggregate.Max);
        Assert.Equal(count, aggregate.Count);
    }

    /// <summary>
    /// EquipmentId and LineId are nullable for cross-system aggregates.
    /// </summary>
    [Fact]
    public void EquipmentIdAndLineId_AreNullable()
    {
        // Act
        var aggregate = new SensorReadingAggregate
        {
            EquipmentId = null,
            LineId = null,
            Type = SensorType.Temperature,
            Bucket = DateTime.UtcNow,
            Average = 0,
            Min = 0,
            Max = 0,
            Count = 0
        };

        // Assert
        Assert.Null(aggregate.EquipmentId);
        Assert.Null(aggregate.LineId);
    }
}