using Bunit;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Components.Admin;
using IndustrialPlanGenerator.Web.Client.Models;
using IndustrialPlanGenerator.Web.Client.Services;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace IndustrialPlanGenerator.Tests.Web.Client.Components;

public class UserDetailTests : BunitContext
{
    [Fact]
    public void UserDetail_WhenOperator_ShouldShowAgeAndShift_NotSpecialty()
    {
        // Arrange: Simulate the services injected by the component
        var userId = Guid.NewGuid();
        var mockUserService = new Mock<UserService>(MockBehavior.Loose, new object[] { null! });
        var mockCatalogService = new Mock<CatalogService>(MockBehavior.Loose, new object[] { null! });
        var mockLineService = new Mock<LineService>(MockBehavior.Loose, new object[] { null! });

        // Create a fake user with the "Operator" role
        var operatorUser = new UserDetailDto(
            userId, 
            "operator1", 
            "Operator", 
            Specialty: null, // Operators do not have a specialty
            Age: 25, 
            ShiftId: Guid.NewGuid(), 
            ShiftName: "Morning", 
            Lines: new List<UserLineDto>()
        );
        
        // Configure the mock to return this user
        mockUserService.Setup(s => s.GetUserByIdAsync(userId))
            .ReturnsAsync(ServiceResult<UserDetailDto>.Success(operatorUser));

        // The component loads the lines on initialization, so this call must be simulated
        mockLineService.Setup(s => s.GetLinesAsync())
            .ReturnsAsync(ServiceResult<List<LineSummaryDto>>.Success(new List<LineSummaryDto>()));

        // Register the mocks in the bUnit container
        Services.AddSingleton(mockUserService.Object);
        Services.AddSingleton(mockCatalogService.Object);
        Services.AddSingleton(mockLineService.Object);

        // Act: Render the component passing the user ID
        var cut = Render<UserDetail>(parameters => parameters
            .Add(p => p.UserId, userId));

        // Assert: Wait for rendering and verify the fields
        cut.WaitForAssertion(() =>
        {
            // Operator fields should be displayed
            Assert.Contains("Age", cut.Markup);
            Assert.Contains("25", cut.Markup);
            Assert.Contains("Shift", cut.Markup);
            Assert.Contains("Morning", cut.Markup);
            
            // The specialty field should NOT be displayed (technicians only)
            Assert.DoesNotContain("Specialty", cut.Markup);
        }, TimeSpan.FromSeconds(10));
    }
}
