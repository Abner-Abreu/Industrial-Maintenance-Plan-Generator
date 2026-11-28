namespace IndustrialPlanGenerator.Tests.Domain.Enums;

using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Tests for <see cref="ReinspectionStatus"/> enum parsing and validation.
/// </summary>
public class ReinspectionStatusTests
{
    /// <summary>
    /// Valid enum names parse correctly (case-insensitive).
    /// </summary>
    [Theory]
    [InlineData("Pending", ReinspectionStatus.Pending)]
    [InlineData("InProgress", ReinspectionStatus.InProgress)]
    [InlineData("Completed", ReinspectionStatus.Completed)]
    [InlineData("pending", ReinspectionStatus.Pending)]
    public void Parse_ValidString_ReturnsCorrectValue(string input, ReinspectionStatus expected)
    {
        var result = Enum.Parse<ReinspectionStatus>(input, ignoreCase: true);
        Assert.Equal(expected, result);
    }

    /// <summary>
    /// Invalid, empty, or unknown strings throw ArgumentException.
    /// </summary>
    [Theory]
    [InlineData("Invalid")]
    [InlineData("")]
    [InlineData("Approved")]
    public void Parse_InvalidString_ThrowsArgumentException(string input)
    {
        Assert.Throws<ArgumentException>(() => Enum.Parse<ReinspectionStatus>(input, ignoreCase: true));
    }

    /// <summary>
    /// Enum.IsDefined returns true for valid values, false for invalid.
    /// </summary>
    [Theory]
    [InlineData(ReinspectionStatus.Pending, true)]
    [InlineData(ReinspectionStatus.InProgress, true)]
    [InlineData(ReinspectionStatus.Completed, true)]
    [InlineData((ReinspectionStatus)999, false)]
    public void IsDefined_ValidValues_ReturnsTrue(ReinspectionStatus value, bool expected)
    {
        Assert.Equal(expected, Enum.IsDefined(value));
    }

    /// <summary>
    /// ToString returns the correct enum member names.
    /// </summary>
    [Fact]
    public void ToString_ReturnsCorrectNames()
    {
        Assert.Equal("Pending", ReinspectionStatus.Pending.ToString());
        Assert.Equal("InProgress", ReinspectionStatus.InProgress.ToString());
        Assert.Equal("Completed", ReinspectionStatus.Completed.ToString());
    }

    /// <summary>
    /// GetValues returns all three defined values.
    /// </summary>
    [Fact]
    public void GetValues_ReturnsAllThreeValues()
    {
        var values = Enum.GetValues<ReinspectionStatus>();
        Assert.Equal(3, values.Length);
    }
}