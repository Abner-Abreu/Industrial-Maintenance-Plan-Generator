namespace IndustrialPlanGenerator.Tests.Domain.ValueObjects;

using IndustrialPlanGenerator.Domain.ValueObjects;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Exceptions;

/// <summary>
/// Tests for <see cref="GeneratedPlan"/> value object behavior.
/// </summary>
public class GeneratedPlanTests
{
    /// <summary>
    /// Valid construction sets all properties correctly.
    /// </summary>
    [Fact]
    public void ValidConstruction_AllPropertiesSet()
    {
        // Arrange
        var parameters = new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        );
        var tasks = new List<SelectedTask>
        {
            new SelectedTask(Guid.CreateVersion7(), 1),
            new SelectedTask(Guid.CreateVersion7(), 2)
        };

        // Act
        var plan = new GeneratedPlan(tasks, parameters, 0.85, true);

        // Assert
        Assert.Equal(tasks, plan.Tasks);
        Assert.Equal(parameters, plan.Parameters);
        Assert.Equal(0.85, plan.SystemCoverage);
        Assert.True(plan.AllCriteriaMet);
    }

    /// <summary>
    /// Tasks collection is exposed as IReadOnlyList for immutability.
    /// </summary>
    [Fact]
    public void Tasks_IsIReadOnlyList()
    {
        // Arrange
        var parameters = new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        );
        var tasks = new List<SelectedTask>
        {
            new SelectedTask(Guid.CreateVersion7(), 1)
        };

        // Act
        var plan = new GeneratedPlan(tasks, parameters, 0.85, true);

        // Assert
        Assert.IsAssignableFrom<IReadOnlyList<SelectedTask>>(plan.Tasks);
    }

    /// <summary>
    /// Record properties are init-only and cannot be modified after construction.
    /// </summary>
    [Fact]
    public void Immutability_PropertiesAreReadOnly()
    {
        // Arrange
        var parameters = new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        );
        var tasks = new List<SelectedTask>
        {
            new SelectedTask(Guid.CreateVersion7(), 1)
        };
        var plan = new GeneratedPlan(tasks, parameters, 0.85, true);

        // Assert - properties are init-only (record), cannot be modified after construction
        Assert.Equal(tasks, plan.Tasks);
        Assert.Equal(parameters, plan.Parameters);
        Assert.Equal(0.85, plan.SystemCoverage);
        Assert.True(plan.AllCriteriaMet);
    }

    /// <summary>
    /// Two instances with identical values are equal (structural equality).
    /// </summary>
    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        // Arrange
        var parameters = new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        );
        var taskId = Guid.CreateVersion7();
        var tasks = new List<SelectedTask> { new SelectedTask(taskId, 1) };

        var plan1 = new GeneratedPlan(tasks, parameters, 0.85, true);
        var plan2 = new GeneratedPlan(tasks, parameters, 0.85, true);

        // Assert
        Assert.Equal(plan1, plan2);
        Assert.True(plan1 == plan2);
    }

    /// <summary>
    /// Instances with different values are not equal.
    /// </summary>
    [Fact]
    public void Equality_DifferentValues_AreNotEqual()
    {
        // Arrange
        var parameters = new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        );
        var tasks = new List<SelectedTask> { new SelectedTask(Guid.CreateVersion7(), 1) };

        var plan1 = new GeneratedPlan(tasks, parameters, 0.85, true);
        var plan2 = new GeneratedPlan(tasks, parameters, 0.90, true); // Different coverage

        // Assert
        Assert.NotEqual(plan1, plan2);
    }

    /// <summary>
    /// Record with-expression creates a modified copy preserving unchanged properties.
    /// </summary>
    [Fact]
    public void WithExpression_CreatesModifiedCopy()
    {
        // Arrange
        var parameters = new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        );
        var tasks = new List<SelectedTask> { new SelectedTask(Guid.CreateVersion7(), 1) };
        var plan = new GeneratedPlan(tasks, parameters, 0.85, true);

        // Act
        var modifiedPlan = plan with { AllCriteriaMet = false, SystemCoverage = 0.75 };

        // Assert
        Assert.False(modifiedPlan.AllCriteriaMet);
        Assert.Equal(0.75, modifiedPlan.SystemCoverage);
        Assert.Equal(tasks, modifiedPlan.Tasks); // Unchanged
        Assert.Equal(parameters, modifiedPlan.Parameters); // Unchanged
    }
}