namespace IndustrialPlanGenerator.Tests.Domain.Enums;

using IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Tests for <see cref="UserRole"/> enum parsing and validation.
/// </summary>
public class UserRoleTests
{
    /// <summary>
    /// Valid enum names parse correctly (case-insensitive).
    /// </summary>
    [Theory]
    [InlineData("Administrator", UserRole.Administrator)]
    [InlineData("PlantManager", UserRole.PlantManager)]
    [InlineData("Technician", UserRole.Technician)]
    [InlineData("Operator", UserRole.Operator)]
    [InlineData("administrator", UserRole.Administrator)]
    public void Parse_ValidString_ReturnsCorrectValue(string input, UserRole expected)
    {
        var result = Enum.Parse<UserRole>(input, ignoreCase: true);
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
        Assert.Throws<ArgumentException>(() => Enum.Parse<UserRole>(input, ignoreCase: true));
    }

    /// <summary>
    /// Enum.IsDefined returns true for valid values, false for invalid.
    /// </summary>
    [Theory]
    [InlineData(UserRole.Administrator, true)]
    [InlineData(UserRole.PlantManager, true)]
    [InlineData(UserRole.Technician, true)]
    [InlineData(UserRole.Operator, true)]
    [InlineData((UserRole)999, false)]
    public void IsDefined_ValidValues_ReturnsTrue(UserRole value, bool expected)
    {
        Assert.Equal(expected, Enum.IsDefined(value));
    }

    /// <summary>
    /// ToString returns the correct enum member names.
    /// </summary>
    [Fact]
    public void ToString_ReturnsCorrectNames()
    {
        Assert.Equal("Administrator", UserRole.Administrator.ToString());
        Assert.Equal("PlantManager", UserRole.PlantManager.ToString());
        Assert.Equal("Technician", UserRole.Technician.ToString());
        Assert.Equal("Operator", UserRole.Operator.ToString());
    }

    /// <summary>
    /// GetValues returns all four defined values.
    /// </summary>
    [Fact]
    public void GetValues_ReturnsAllFourValues()
    {
        var values = Enum.GetValues<UserRole>();
        Assert.Equal(4, values.Length);
    }
}