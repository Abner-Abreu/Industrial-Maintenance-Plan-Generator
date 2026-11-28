namespace IndustrialPlanGenerator.Tests.Domain.Enums;

using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Tests for <see cref="SensorType"/> enum parsing and validation.
/// </summary>
public class SensorTypeTests
{
    /// <summary>
    /// Valid enum names parse correctly (case-insensitive).
    /// </summary>
    [Theory]
    [InlineData("Temperature", SensorType.Temperature)]
    [InlineData("Vibration", SensorType.Vibration)]
    [InlineData("Pressure", SensorType.Pressure)]
    [InlineData("temperature", SensorType.Temperature)]
    public void Parse_ValidString_ReturnsCorrectValue(string input, SensorType expected)
    {
        var result = Enum.Parse<SensorType>(input, ignoreCase: true);
        Assert.Equal(expected, result);
    }

    /// <summary>
    /// Invalid, empty, or unknown strings throw ArgumentException.
    /// </summary>
    [Theory]
    [InlineData("Invalid")]
    [InlineData("")]
    [InlineData("Humidity")]
    public void Parse_InvalidString_ThrowsArgumentException(string input)
    {
        Assert.Throws<ArgumentException>(() => Enum.Parse<SensorType>(input, ignoreCase: true));
    }

    /// <summary>
    /// Enum.IsDefined returns true for valid values, false for invalid.
    /// </summary>
    [Theory]
    [InlineData(SensorType.Temperature, true)]
    [InlineData(SensorType.Vibration, true)]
    [InlineData(SensorType.Pressure, true)]
    [InlineData((SensorType)999, false)]
    public void IsDefined_ValidValues_ReturnsTrue(SensorType value, bool expected)
    {
        Assert.Equal(expected, Enum.IsDefined(value));
    }

    /// <summary>
    /// ToString returns the correct enum member names.
    /// </summary>
    [Fact]
    public void ToString_ReturnsCorrectNames()
    {
        Assert.Equal("Temperature", SensorType.Temperature.ToString());
        Assert.Equal("Vibration", SensorType.Vibration.ToString());
        Assert.Equal("Pressure", SensorType.Pressure.ToString());
    }

    /// <summary>
    /// GetValues returns all three defined values.
    /// </summary>
    [Fact]
    public void GetValues_ReturnsAllThreeValues()
    {
        var values = Enum.GetValues<SensorType>();
        Assert.Equal(3, values.Length);
    }
}