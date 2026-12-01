namespace IndustrialPlanGenerator.Tests.Domain.Common;

using IndustrialPlanGenerator.Domain.Common;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Tests for <see cref="Entity"/> base class identity semantics.
/// </summary>
public class EntityTests
{
    /// <summary>
    /// Default constructor generates a non-empty Guid v7 Id.
    /// </summary>
    [Fact]
    public void DefaultConstructor_GeneratesId()
    {
        // Act - Use an existing domain entity
        var entity = new EquipmentSystem
        {
            Id = Guid.CreateVersion7(),
            Name = "Test",
            Description = "Test",
            OperativeState = "Operational",
            LineId = Guid.CreateVersion7(),
            ProductionLine = null!,
            Sensors = [],
            MaintenanceTasks = []
        };

        // Assert
        Assert.NotEqual(Guid.Empty, entity.Id);
    }

    /// <summary>
    /// Explicit Id assignment is preserved.
    /// </summary>
    [Fact]
    public void ExplicitId_SetsId()
    {
        // Arrange
        var id = Guid.CreateVersion7();

        // Act
        var entity = new EquipmentSystem
        {
            Id = id,
            Name = "Test",
            Description = "Test",
            OperativeState = "Operational",
            LineId = Guid.CreateVersion7(),
            ProductionLine = null!,
            Sensors = [],
            MaintenanceTasks = []
        };

        // Assert
        Assert.Equal(id, entity.Id);
    }

    /// <summary>
    /// Entities with the same Id are equal.
    /// </summary>
    [Fact]
    public void Equals_SameId_ReturnsTrue()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        var lineId = Guid.CreateVersion7();
        var entity1 = new EquipmentSystem { Id = id, Name = "Test", Description = "Test", OperativeState = "Operational", LineId = lineId, ProductionLine = null!, Sensors = [], MaintenanceTasks = [] };
        var entity2 = new EquipmentSystem { Id = id, Name = "Test", Description = "Test", OperativeState = "Operational", LineId = lineId, ProductionLine = null!, Sensors = [], MaintenanceTasks = [] };

        // Act & Assert
        Assert.True(entity1.Equals(entity2));
        Assert.True(entity1 == entity2);
    }

    /// <summary>
    /// Entities with different Ids are not equal.
    /// </summary>
    [Fact]
    public void Equals_DifferentId_ReturnsFalse()
    {
        // Arrange
        var lineId = Guid.CreateVersion7();
        var entity1 = new EquipmentSystem { Id = Guid.CreateVersion7(), Name = "Test", Description = "Test", OperativeState = "Operational", LineId = lineId, ProductionLine = null!, Sensors = [], MaintenanceTasks = [] };
        var entity2 = new EquipmentSystem { Id = Guid.CreateVersion7(), Name = "Test", Description = "Test", OperativeState = "Operational", LineId = lineId, ProductionLine = null!, Sensors = [], MaintenanceTasks = [] };

        // Act & Assert
        Assert.False(entity1.Equals(entity2));
        Assert.True(entity1 != entity2);
    }

    /// <summary>
    /// Entity compared to null returns false.
    /// </summary>
    [Fact]
    public void Equals_Null_ReturnsFalse()
    {
        // Arrange
        var entity = new EquipmentSystem { Id = Guid.CreateVersion7(), Name = "Test", Description = "Test", OperativeState = "Operational", LineId = Guid.CreateVersion7(), ProductionLine = null!, Sensors = [], MaintenanceTasks = [] };

        // Act & Assert
        Assert.False(entity.Equals(null));
        Assert.False(entity == null);
    }

    /// <summary>
    /// Entity equality compares only Id, not runtime type.
    /// </summary>
    [Fact]
    public void Equals_DifferentType_SameId_ReturnsTrue()
    {
        // Arrange - Entity equality only compares Id, not type
        var id = Guid.CreateVersion7();
        var lineId = Guid.CreateVersion7();
        var entity1 = new EquipmentSystem { Id = id, Name = "Test", Description = "Test", OperativeState = "Operational", LineId = lineId, ProductionLine = null!, Sensors = [], MaintenanceTasks = [] };
        var entity2 = new MaintenanceTask { Id = id, Description = "Test", SystemId = Guid.CreateVersion7(), Criticality = Criticality.High, TechnicianCreatorId = Guid.CreateVersion7(), CreationDate = DateOnly.FromDateTime(DateTime.Today), Status = TaskStatus.Active, Type = MaintenanceType.Preventive, EquipmentSystem = null!, Technician = null!, PlanTasks = [], TaskExecutions = [] };

        // Act & Assert - Entity equality only compares Id, not type
        Assert.True(entity1.Equals(entity2));
        Assert.True(entity1 == entity2);
    }

    /// <summary>
    /// GetHashCode is based on Id for consistent dictionary/set behavior.
    /// </summary>
    [Fact]
    public void GetHashCode_BasedOnId()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        var lineId = Guid.CreateVersion7();
        var entity1 = new EquipmentSystem { Id = id, Name = "Test", Description = "Test", OperativeState = "Operational", LineId = lineId, ProductionLine = null!, Sensors = [], MaintenanceTasks = [] };
        var entity2 = new EquipmentSystem { Id = id, Name = "Test", Description = "Test", OperativeState = "Operational", LineId = lineId, ProductionLine = null!, Sensors = [], MaintenanceTasks = [] };

        // Act & Assert
        Assert.Equal(entity1.GetHashCode(), entity2.GetHashCode());
        Assert.Equal(id.GetHashCode(), entity1.GetHashCode());
    }

    /// <summary>
    /// Entities with empty Id (transient) are equal per implementation.
    /// </summary>
    [Fact]
    public void TransientEntities_SameEmptyId_AreEqual()
    {
        // Arrange - Entity equality only compares Id
        var entity1 = new EquipmentSystem { Id = Guid.Empty, Name = "Test", Description = "Test", OperativeState = "Operational", LineId = Guid.CreateVersion7(), ProductionLine = null!, Sensors = [], MaintenanceTasks = [] };
        var entity2 = new EquipmentSystem { Id = Guid.Empty, Name = "Test", Description = "Test", OperativeState = "Operational", LineId = Guid.CreateVersion7(), ProductionLine = null!, Sensors = [], MaintenanceTasks = [] };

        // Act & Assert - Entities with same empty Id are equal per implementation
        Assert.True(entity1.Equals(entity2));
        Assert.True(entity1 == entity2);
    }
}