namespace IndustrialPlanGenerator.Tests.Domain.Enums;

using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Tests for <see cref="Criticality"/> enum parsing and validation.
/// </summary>
public class CriticalityTests
{
    /// <summary>
    /// Valid enum names parse correctly (case-insensitive).
    /// </summary>
    [Theory]
    [InlineData("Low", Criticality.Low)]
    [InlineData("Medium", Criticality.Medium)]
    [InlineData("High", Criticality.High)]
    [InlineData("low", Criticality.Low)]
    [InlineData("MEDIUM", Criticality.Medium)]
    [InlineData("high", Criticality.High)]
    public void Parse_ValidString_ReturnsCorrectValue(string input, Criticality expected)
    {
        var result = Enum.Parse<Criticality>(input, ignoreCase: true);
        Assert.Equal(expected, result);
    }

    /// <summary>
    /// Invalid or unknown strings throw ArgumentException.
    /// </summary>
    [Theory]
    [InlineData("Invalid")]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Critical")]
    public void Parse_InvalidString_ThrowsArgumentException(string input)
    {
        Assert.Throws<ArgumentException>(() => Enum.Parse<Criticality>(input, ignoreCase: true));
    }

    /// <summary>
    /// Enum.IsDefined returns true for valid values, false for invalid.
    /// </summary>
    [Theory]
    [InlineData(Criticality.Low, true)]
    [InlineData(Criticality.Medium, true)]
    [InlineData(Criticality.High, true)]
    [InlineData((Criticality)999, false)]
    public void IsDefined_ValidValues_ReturnsTrue(Criticality value, bool expected)
    {
        Assert.Equal(expected, Enum.IsDefined(value));
    }

    /// <summary>
    /// ToString returns the correct enum member names.
    /// </summary>
    [Fact]
    public void ToString_ReturnsCorrectNames()
    {
        Assert.Equal("Low", Criticality.Low.ToString());
        Assert.Equal("Medium", Criticality.Medium.ToString());
        Assert.Equal("High", Criticality.High.ToString());
    }

    /// <summary>
    /// GetValues returns all three defined values.
    /// </summary>
    [Fact]
    public void GetValues_ReturnsAllThreeValues()
    {
        var values = Enum.GetValues<Criticality>();
        Assert.Equal(3, values.Length);
        Assert.Contains(Criticality.Low, values);
        Assert.Contains(Criticality.Medium, values);
        Assert.Contains(Criticality.High, values);
    }
}