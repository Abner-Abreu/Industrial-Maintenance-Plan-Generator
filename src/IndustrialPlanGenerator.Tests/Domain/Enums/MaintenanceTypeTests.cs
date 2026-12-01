namespace IndustrialPlanGenerator.Tests.Domain.Enums;

using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Tests for <see cref="MaintenanceType"/> enum parsing and validation.
/// </summary>
public class MaintenanceTypeTests
{
    /// <summary>
    /// Valid enum names parse correctly (case-insensitive).
    /// </summary>
    [Theory]
    [InlineData("Preventive", MaintenanceType.Preventive)]
    [InlineData("Corrective", MaintenanceType.Corrective)]
    [InlineData("Predictive", MaintenanceType.Predictive)]
    [InlineData("preventive", MaintenanceType.Preventive)]
    [InlineData("CORRECTIVE", MaintenanceType.Corrective)]
    public void Parse_ValidString_ReturnsCorrectValue(string input, MaintenanceType expected)
    {
        var result = Enum.Parse<MaintenanceType>(input, ignoreCase: true);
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
        Assert.Throws<ArgumentException>(() => Enum.Parse<MaintenanceType>(input, ignoreCase: true));
    }

    /// <summary>
    /// Enum.IsDefined returns true for valid values, false for invalid.
    /// </summary>
    [Theory]
    [InlineData(MaintenanceType.Preventive, true)]
    [InlineData(MaintenanceType.Corrective, true)]
    [InlineData(MaintenanceType.Predictive, true)]
    [InlineData((MaintenanceType)999, false)]
    public void IsDefined_ValidValues_ReturnsTrue(MaintenanceType value, bool expected)
    {
        Assert.Equal(expected, Enum.IsDefined(value));
    }

    /// <summary>
    /// ToString returns the correct enum member names.
    /// </summary>
    [Fact]
    public void ToString_ReturnsCorrectNames()
    {
        Assert.Equal("Preventive", MaintenanceType.Preventive.ToString());
        Assert.Equal("Corrective", MaintenanceType.Corrective.ToString());
        Assert.Equal("Predictive", MaintenanceType.Predictive.ToString());
    }

    /// <summary>
    /// GetValues returns all three defined values.
    /// </summary>
    [Fact]
    public void GetValues_ReturnsAllThreeValues()
    {
        var values = Enum.GetValues<MaintenanceType>();
        Assert.Equal(3, values.Length);
        Assert.Contains(MaintenanceType.Preventive, values);
        Assert.Contains(MaintenanceType.Corrective, values);
        Assert.Contains(MaintenanceType.Predictive, values);
    }
}