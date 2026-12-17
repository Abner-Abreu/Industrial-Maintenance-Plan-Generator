namespace IndustrialPlanGenerator.Tests.Domain.Enums;

using IndustrialPlanGenerator.Domain.Entities; // TaskStatus is in Entities namespace

/// <summary>
/// Tests for <see cref="TaskStatus"/> enum parsing and validation.
/// </summary>
public class TaskStatusTests
{
    /// <summary>
    /// Valid enum names parse correctly (case-insensitive).
    /// </summary>
    [Theory]
    [InlineData("Active", TaskStatus.Active)]
    [InlineData("Duplicated", TaskStatus.Duplicated)]
    [InlineData("active", TaskStatus.Active)]
    public void Parse_ValidString_ReturnsCorrectValue(string input, TaskStatus expected)
    {
        var result = Enum.Parse<TaskStatus>(input, ignoreCase: true);
        Assert.Equal(expected, result);
    }

    /// <summary>
    /// Invalid, empty, or unknown strings throw ArgumentException.
    /// </summary>
    [Theory]
    [InlineData("Invalid")]
    [InlineData("")]
    [InlineData("Pending")]
    [InlineData("Completed")]
    public void Parse_InvalidString_ThrowsArgumentException(string input)
    {
        Assert.Throws<ArgumentException>(() => Enum.Parse<TaskStatus>(input, ignoreCase: true));
    }

    /// <summary>
    /// Enum.IsDefined returns true for valid values, false for invalid.
    /// </summary>
    [Theory]
    [InlineData(TaskStatus.Active, true)]
    [InlineData(TaskStatus.Duplicated, true)]
    [InlineData((TaskStatus)999, false)]
    public void IsDefined_ValidValues_ReturnsTrue(TaskStatus value, bool expected)
    {
        Assert.Equal(expected, Enum.IsDefined(value));
    }

    /// <summary>
    /// ToString returns the correct enum member names.
    /// </summary>
    [Fact]
    public void ToString_ReturnsCorrectNames()
    {
        Assert.Equal("Active", TaskStatus.Active.ToString());
        Assert.Equal("Duplicated", TaskStatus.Duplicated.ToString());
    }

    /// <summary>
    /// GetValues returns both defined values.
    /// </summary>
    [Fact]
    public void GetValues_ReturnsBothValues()
    {
        var values = Enum.GetValues<TaskStatus>();
        Assert.Equal(2, values.Length);
    }
}