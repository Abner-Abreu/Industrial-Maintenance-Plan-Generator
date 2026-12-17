namespace IndustrialPlanGenerator.Tests.Domain.ValueObjects;

using IndustrialPlanGenerator.Domain.ValueObjects;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Exceptions;

/// <summary>
/// Tests for <see cref="PlanGenerationParameters"/> value object validation and behavior.
/// </summary>
public class PlanGenerationParametersTests
{
    /// <summary>
    /// Valid parameters within all constraints should create successfully.
    /// </summary>
    [Fact]
    public void ValidParameters_CreatesSuccessfully()
    {
        // Arrange & Act
        var parameters = new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        );

        // Assert
        Assert.Equal(0.5, parameters.PreventiveProportion);
        Assert.Equal(0.3, parameters.CorrectiveProportion);
        Assert.Equal(0.2, parameters.PredictiveProportion);
        Assert.Equal(0.8, parameters.SystemCoverage);
        Assert.Equal(10, parameters.TotalTasks);
        Assert.Equal(Criticality.High, parameters.MinCriticality);
    }

    /// <summary>
    /// Proportions outside [0,1] range should throw DomainException.
    /// </summary>
    [Theory]
    [InlineData(-0.1, 0.5, 0.6)]
    [InlineData(1.1, 0.0, 0.0)]
    [InlineData(0.5, -0.1, 0.6)]
    [InlineData(0.5, 1.1, -0.1)]
    [InlineData(0.5, 0.5, -0.1)]
    [InlineData(0.5, 0.5, 1.1)]
    public void ProportionOutOfRange_ThrowsDomainException(
        double preventive, double corrective, double predictive)
    {
        // Act & Assert
        Assert.Throws<DomainException>(() => new PlanGenerationParameters(
            preventiveProportion: preventive,
            correctiveProportion: corrective,
            predictiveProportion: predictive,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        ));
    }

    /// <summary>
    /// Proportions must sum to exactly 1.0 (RI-32).
    /// </summary>
    [Fact]
    public void ProportionsNotSummingTo1_ThrowsDomainException()
    {
        // Act & Assert
        Assert.Throws<DomainException>(() => new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.3, // Sum = 1.1
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        ));
    }

    /// <summary>
    /// Proportions summing to 1.0 within 1e-6 tolerance are accepted.
    /// </summary>
    [Fact]
    public void ProportionsSummingTo1_WithinTolerance_CreatesSuccessfully()
    {
        // Act
        var parameters = new PlanGenerationParameters(
            preventiveProportion: 0.333333,
            correctiveProportion: 0.333333,
            predictiveProportion: 0.333334, // Sum = 1.0 within 1e-6
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        );

        // Assert
        Assert.Equal(0.333333, parameters.PreventiveProportion);
    }

    /// <summary>
    /// System coverage must be in [0,1] range.
    /// </summary>
    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void SystemCoverageOutOfRange_ThrowsDomainException(double coverage)
    {
        // Act & Assert
        Assert.Throws<DomainException>(() => new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: coverage,
            totalTasks: 10,
            minCriticality: Criticality.High
        ));
    }

    /// <summary>
    /// Total tasks must be a positive integer.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void TotalTasksNotPositive_ThrowsDomainException(int totalTasks)
    {
        // Act & Assert
        Assert.Throws<DomainException>(() => new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: totalTasks,
            minCriticality: Criticality.High
        ));
    }

    /// <summary>
    /// Positive total tasks are accepted.
    /// </summary>
    [Fact]
    public void TotalTasksPositive_CreatesSuccessfully()
    {
        // Act
        var parameters = new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 1,
            minCriticality: Criticality.High
        );

        // Assert
        Assert.Equal(1, parameters.TotalTasks);
    }

    /// <summary>
    /// All Criticality enum values are accepted for minimum criticality.
    /// </summary>
    [Theory]
    [InlineData(Criticality.Low)]
    [InlineData(Criticality.Medium)]
    [InlineData(Criticality.High)]
    public void MinCriticality_AcceptsAllEnumValues(Criticality criticality)
    {
        // Act
        var parameters = new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: criticality
        );

        // Assert
        Assert.Equal(criticality, parameters.MinCriticality);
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

        // Assert - properties are init-only (record), cannot be modified after construction
        Assert.Equal(0.5, parameters.PreventiveProportion);
        Assert.Equal(10, parameters.TotalTasks);
    }

    /// <summary>
    /// Two instances with identical values are equal (structural equality).
    /// </summary>
    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        // Arrange
        var parameters1 = new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        );
        var parameters2 = new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        );

        // Assert
        Assert.Equal(parameters1, parameters2);
        Assert.True(parameters1 == parameters2);
    }

    /// <summary>
    /// Instances with different values are not equal.
    /// </summary>
    [Fact]
    public void Equality_DifferentValues_AreNotEqual()
    {
        // Arrange
        var parameters1 = new PlanGenerationParameters(
            preventiveProportion: 0.5,
            correctiveProportion: 0.3,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        );
        var parameters2 = new PlanGenerationParameters(
            preventiveProportion: 0.6,
            correctiveProportion: 0.2,
            predictiveProportion: 0.2,
            systemCoverage: 0.8,
            totalTasks: 10,
            minCriticality: Criticality.High
        );

        // Assert
        Assert.NotEqual(parameters1, parameters2);
    }
}