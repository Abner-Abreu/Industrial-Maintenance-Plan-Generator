namespace IndustrialPlanGenerator.Tests.Domain.Exceptions;

using IndustrialPlanGenerator.Domain.Exceptions;

/// <summary>
/// Tests for <see cref="DomainException"/> and derived exceptions.
/// </summary>
public class DomainExceptionTests
{
    /// <summary>
    /// Default constructor creates a valid exception instance.
    /// </summary>
    [Fact]
    public void DefaultConstructor_CreatesException()
    {
        // Act
        var exception = new DomainException();

        // Assert
        Assert.NotNull(exception);
        Assert.IsType<DomainException>(exception);
    }

    /// <summary>
    /// Message constructor sets the exception message.
    /// </summary>
    [Fact]
    public void MessageConstructor_SetsMessage()
    {
        // Arrange
        const string message = "Test domain error";

        // Act
        var exception = new DomainException(message);

        // Assert
        Assert.Equal(message, exception.Message);
    }

    /// <summary>
    /// Message and inner exception constructor sets both properties.
    /// </summary>
    [Fact]
    public void MessageAndInnerExceptionConstructor_SetsBoth()
    {
        // Arrange
        const string message = "Test domain error";
        var innerException = new InvalidOperationException("Inner error");

        // Act
        var exception = new DomainException(message, innerException);

        // Assert
        Assert.Equal(message, exception.Message);
        Assert.Equal(innerException, exception.InnerException);
    }

    /// <summary>
    /// EntityNotFoundException derives from DomainException.
    /// </summary>
    [Fact]
    public void EntityNotFoundException_DerivesFromDomainException()
    {
        // Act
        var exception = new EntityNotFoundException(typeof(string), Guid.CreateVersion7());

        // Assert
        Assert.IsAssignableFrom<DomainException>(exception);
    }

    /// <summary>
    /// InvalidPlanStateException derives from DomainException.
    /// </summary>
    [Fact]
    public void InvalidPlanStateException_DerivesFromDomainException()
    {
        // Act
        var exception = new InvalidPlanStateException("Invalid state");

        // Assert
        Assert.IsAssignableFrom<DomainException>(exception);
    }

    /// <summary>
    /// PlanGenerationException derives from DomainException.
    /// </summary>
    [Fact]
    public void PlanGenerationException_DerivesFromDomainException()
    {
        // Act
        var exception = new PlanGenerationException("Generation failed");

        // Assert
        Assert.IsAssignableFrom<DomainException>(exception);
    }

    /// <summary>
    /// EntityNotFoundException message contains the entity type name and ID.
    /// </summary>
    [Fact]
    public void EntityNotFoundException_MessageContainsTypeAndId()
    {
        // Arrange
        var id = Guid.CreateVersion7();

        // Act
        var exception = new EntityNotFoundException(typeof(User), id);

        // Assert
        Assert.Contains("User", exception.Message);
        Assert.Contains(id.ToString(), exception.Message);
    }
}

// Minimal User type for test compilation
file class User { }