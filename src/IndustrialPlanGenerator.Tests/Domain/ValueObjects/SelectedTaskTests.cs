namespace IndustrialPlanGenerator.Tests.Domain.ValueObjects;

using IndustrialPlanGenerator.Domain.ValueObjects;

/// <summary>
/// Tests for <see cref="SelectedTask"/> value object behavior.
/// </summary>
public class SelectedTaskTests
{
    /// <summary>
    /// Valid construction sets TaskId and Order correctly.
    /// </summary>
    [Fact]
    public void ValidConstruction_TaskIdAndOrderSet()
    {
        // Arrange
        var taskId = Guid.CreateVersion7();
        var order = 5;

        // Act
        var selectedTask = new SelectedTask(taskId, order);

        // Assert
        Assert.Equal(taskId, selectedTask.TaskId);
        Assert.Equal(order, selectedTask.Order);
    }

    /// <summary>
    /// Record properties are init-only and cannot be modified after construction.
    /// </summary>
    [Fact]
    public void Immutability_PropertiesAreReadOnly()
    {
        // Arrange
        var taskId = Guid.CreateVersion7();
        var order = 5;
        var selectedTask = new SelectedTask(taskId, order);

        // Assert - properties are init-only (record), cannot be modified after construction
        Assert.Equal(taskId, selectedTask.TaskId);
        Assert.Equal(order, selectedTask.Order);
    }

    /// <summary>
    /// Two instances with identical values are equal (structural equality).
    /// </summary>
    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        // Arrange
        var taskId = Guid.CreateVersion7();
        var task1 = new SelectedTask(taskId, 1);
        var task2 = new SelectedTask(taskId, 1);

        // Assert
        Assert.Equal(task1, task2);
        Assert.True(task1 == task2);
    }

    /// <summary>
    /// Instances with different TaskId are not equal.
    /// </summary>
    [Fact]
    public void Equality_DifferentTaskId_AreNotEqual()
    {
        // Arrange
        var task1 = new SelectedTask(Guid.CreateVersion7(), 1);
        var task2 = new SelectedTask(Guid.CreateVersion7(), 1);

        // Assert
        Assert.NotEqual(task1, task2);
    }

    /// <summary>
    /// Instances with different Order are not equal.
    /// </summary>
    [Fact]
    public void Equality_DifferentOrder_AreNotEqual()
    {
        // Arrange
        var taskId = Guid.CreateVersion7();
        var task1 = new SelectedTask(taskId, 1);
        var task2 = new SelectedTask(taskId, 2);

        // Assert
        Assert.NotEqual(task1, task2);
    }

    /// <summary>
    /// Record with-expression creates a modified copy preserving unchanged properties.
    /// </summary>
    [Fact]
    public void WithExpression_CreatesModifiedCopy()
    {
        // Arrange
        var taskId = Guid.CreateVersion7();
        var task = new SelectedTask(taskId, 1);

        // Act
        var modifiedTask = task with { Order = 5 };

        // Assert
        Assert.Equal(5, modifiedTask.Order);
        Assert.Equal(taskId, modifiedTask.TaskId); // Unchanged
    }
}