namespace IndustrialPlanGenerator.Tests.Domain.Enums;

using IndustrialPlanGenerator.Domain.Entities; // PlanStatus is in Entities namespace

/// <summary>
/// Tests for <see cref="PlanStatus"/> enum parsing and validation.
/// </summary>
public class PlanStatusTests
{
    /// <summary>
    /// Valid enum names parse correctly (case-insensitive).
    /// </summary>
    [Theory]
    [InlineData("Generated", PlanStatus.Generated)]
    [InlineData("Validated", PlanStatus.Validated)]
    [InlineData("Rejected", PlanStatus.Rejected)]
    [InlineData("generated", PlanStatus.Generated)]
    public void Parse_ValidString_ReturnsCorrectValue(string input, PlanStatus expected)
    {
        var result = Enum.Parse<PlanStatus>(input, ignoreCase: true);
        Assert.Equal(expected, result);
    }

    /// <summary>
    /// Invalid or empty strings throw ArgumentException.
    /// </summary>
    [Theory]
    [InlineData("Invalid")]
    [InlineData("")]
    public void Parse_InvalidString_ThrowsArgumentException(string input)
    {
        Assert.Throws<ArgumentException>(() => Enum.Parse<PlanStatus>(input, ignoreCase: true));
    }

    /// <summary>
    /// Enum.IsDefined returns true for valid values, false for invalid.
    /// </summary>
    [Theory]
    [InlineData(PlanStatus.Generated, true)]
    [InlineData(PlanStatus.Validated, true)]
    [InlineData(PlanStatus.Rejected, true)]
    [InlineData((PlanStatus)999, false)]
    public void IsDefined_ValidValues_ReturnsTrue(PlanStatus value, bool expected)
    {
        Assert.Equal(expected, Enum.IsDefined(value));
    }

    /// <summary>
    /// ToString returns the correct enum member names.
    /// </summary>
    [Fact]
    public void ToString_ReturnsCorrectNames()
    {
        Assert.Equal("Generated", PlanStatus.Generated.ToString());
        Assert.Equal("Validated", PlanStatus.Validated.ToString());
        Assert.Equal("Rejected", PlanStatus.Rejected.ToString());
    }

    /// <summary>
    /// GetValues returns all three defined values.
    /// </summary>
    [Fact]
    public void GetValues_ReturnsAllThreeValues()
    {
        var values = Enum.GetValues<PlanStatus>();
        Assert.Equal(3, values.Length);
    }
}