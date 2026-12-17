namespace IndustrialPlanGenerator.Tests.Domain.Enums;

using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Tests for <see cref="TechnicianPermission"/> enum parsing and validation.
/// </summary>
public class TechnicianPermissionTests
{
    /// <summary>
    /// Valid enum names parse correctly (case-insensitive).
    /// </summary>
    [Theory]
    [InlineData("Generate", TechnicianPermission.Generate)]
    [InlineData("Validate", TechnicianPermission.Validate)]
    [InlineData("generate", TechnicianPermission.Generate)]
    public void Parse_ValidString_ReturnsCorrectValue(string input, TechnicianPermission expected)
    {
        var result = Enum.Parse<TechnicianPermission>(input, ignoreCase: true);
        Assert.Equal(expected, result);
    }

    /// <summary>
    /// Invalid, empty, or unknown strings throw ArgumentException.
    /// </summary>
    [Theory]
    [InlineData("Invalid")]
    [InlineData("")]
    [InlineData("GenerateAndValidate")]
    public void Parse_InvalidString_ThrowsArgumentException(string input)
    {
        Assert.Throws<ArgumentException>(() => Enum.Parse<TechnicianPermission>(input, ignoreCase: true));
    }

    /// <summary>
    /// Enum.IsDefined returns true for valid values, false for invalid.
    /// </summary>
    [Theory]
    [InlineData(TechnicianPermission.Generate, true)]
    [InlineData(TechnicianPermission.Validate, true)]
    [InlineData((TechnicianPermission)999, false)]
    public void IsDefined_ValidValues_ReturnsTrue(TechnicianPermission value, bool expected)
    {
        Assert.Equal(expected, Enum.IsDefined(value));
    }

    /// <summary>
    /// ToString returns the correct enum member names.
    /// </summary>
    [Fact]
    public void ToString_ReturnsCorrectNames()
    {
        Assert.Equal("Generate", TechnicianPermission.Generate.ToString());
        Assert.Equal("Validate", TechnicianPermission.Validate.ToString());
    }

    /// <summary>
    /// GetValues returns both defined values.
    /// </summary>
    [Fact]
    public void GetValues_ReturnsBothValues()
    {
        var values = Enum.GetValues<TechnicianPermission>();
        Assert.Equal(2, values.Length);
    }
}