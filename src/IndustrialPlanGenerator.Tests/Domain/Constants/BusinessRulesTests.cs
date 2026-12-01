namespace IndustrialPlanGenerator.Tests.Domain.Constants;

using IndustrialPlanGenerator.Domain.Constants;

/// <summary>
/// Tests for <see cref="BusinessRules"/> constant values.
/// </summary>
public class BusinessRulesTests
{
    /// <summary>
    /// Minimum operator age is 18 (RI-27).
    /// </summary>
    [Fact]
    public void MinimumOperatorAge_Is18()
    {
        Assert.Equal(18, BusinessRules.MinimumOperatorAge);
    }

    /// <summary>
    /// Top unfulfilled tasks count for dashboard is 10 (RF-22).
    /// </summary>
    [Fact]
    public void TopUnfulfilledTasksCount_Is10()
    {
        Assert.Equal(10, BusinessRules.TopUnfulfilledTasksCount);
    }

    /// <summary>
    /// Maximum tasks per plan is 100.
    /// </summary>
    [Fact]
    public void MaxTasksPerPlan_Is100()
    {
        Assert.Equal(100, BusinessRules.MaxTasksPerPlan);
    }

    /// <summary>
    /// Equipment status cache TTL is 5 minutes (RNF-03/RNF-01).
    /// </summary>
    [Fact]
    public void EquipmentStatusCacheTtl_Is5Minutes()
    {
        Assert.Equal(TimeSpan.FromMinutes(5), BusinessRules.EquipmentStatusCacheTtl);
    }

    /// <summary>
    /// Maximum task description length is 500 characters.
    /// </summary>
    [Fact]
    public void MaxTaskDescriptionLength_Is500()
    {
        Assert.Equal(500, BusinessRules.MaxTaskDescriptionLength);
    }

    /// <summary>
    /// Maximum observation length is 1000 characters.
    /// </summary>
    [Fact]
    public void MaxObservationLength_Is1000()
    {
        Assert.Equal(1000, BusinessRules.MaxObservationLength);
    }
}