namespace IndustrialPlanGenerator.Tests.Domain.Enums;

using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Tests for <see cref="ValidationResult"/> enum parsing and validation.
/// </summary>
public class ValidationResultTests
{
    /// <summary>
    /// Valid enum names parse correctly (case-insensitive).
    /// </summary>
    [Theory]
    [InlineData("Approved", ValidationResult.Approved)]
    [InlineData("Rejected", ValidationResult.Rejected)]
    [InlineData("approved", ValidationResult.Approved)]
    public void Parse_ValidString_ReturnsCorrectValue(string input, ValidationResult expected)
    {
        var result = Enum.Parse<ValidationResult>(input, ignoreCase: true);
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
        Assert.Throws<ArgumentException>(() => Enum.Parse<ValidationResult>(input, ignoreCase: true));
    }

    /// <summary>
    /// Enum.IsDefined returns true for valid values, false for invalid.
    /// </summary>
    [Theory]
    [InlineData(ValidationResult.Approved, true)]
    [InlineData(ValidationResult.Rejected, true)]
    [InlineData((ValidationResult)999, false)]
    public void IsDefined_ValidValues_ReturnsTrue(ValidationResult value, bool expected)
    {
        Assert.Equal(expected, Enum.IsDefined(value));
    }

    /// <summary>
    /// ToString returns the correct enum member names.
    /// </summary>
    [Fact]
    public void ToString_ReturnsCorrectNames()
    {
        Assert.Equal("Approved", ValidationResult.Approved.ToString());
        Assert.Equal("Rejected", ValidationResult.Rejected.ToString());
    }

    /// <summary>
    /// GetValues returns both defined values.
    /// </summary>
    [Fact]
    public void GetValues_ReturnsBothValues()
    {
        var values = Enum.GetValues<ValidationResult>();
        Assert.Equal(2, values.Length);
    }
}