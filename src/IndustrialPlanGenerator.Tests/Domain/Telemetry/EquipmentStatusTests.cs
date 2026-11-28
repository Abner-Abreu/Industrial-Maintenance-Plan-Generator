namespace IndustrialPlanGenerator.Tests.Domain.Telemetry;

using IndustrialPlanGenerator.Domain.Telemetry;

/// <summary>
/// Tests for <see cref="EquipmentStatus"/> data contract.
/// </summary>
public class EquipmentStatusTests
{
    /// <summary>
    /// All properties can be set and read correctly.
    /// </summary>
    [Fact]
    public void Properties_CanBeSetAndRead()
    {
        // Arrange
        var equipmentId = Guid.CreateVersion7();
        var operatingStatus = "Operational";
        var lastUpdated = DateTime.UtcNow;

        // Act
        var status = new EquipmentStatus
        {
            EquipmentId = equipmentId,
            OperatingStatus = operatingStatus,
            LastUpdated = lastUpdated
        };

        // Assert
        Assert.Equal(equipmentId, status.EquipmentId);
        Assert.Equal(operatingStatus, status.OperatingStatus);
        Assert.Equal(lastUpdated, status.LastUpdated);
    }
}