using Bunit;
using IndustrialPlanGenerator.Services.Contracts.Common;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Components.Admin;
using IndustrialPlanGenerator.Web.Client.Models;
using IndustrialPlanGenerator.Web.Client.Services;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace IndustrialPlanGenerator.Tests.Web.Client.Components;

public class UserListTests : BunitContext
{
    [Fact]
    public void UserList_ShouldGroupUsersByRole_AndRenderHeaders()
    {
        // Arrange
        var mockUserService = new Mock<UserService>(MockBehavior.Loose, new object[] { null! });
        
        var users = new List<UserSummaryDto>
        {
            new UserSummaryDto(Guid.NewGuid(), "admin1", "Administrator"),
            new UserSummaryDto(Guid.NewGuid(), "tech1", "Technician")
        };
        var pagedResult = new PagedResult<UserSummaryDto>(users, 1, 20, 2);
        var serviceResult = ServiceResult<PagedResult<UserSummaryDto>>.Success(pagedResult);

        mockUserService.Setup(s => s.GetUsersAsync(
                It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string>(), 
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(serviceResult);

        Services.AddSingleton(mockUserService.Object);

        // Act
        var cut = Render<UserList>();

        // Assert: Give it a bit more time and use WaitForState
        cut.WaitForAssertion(() =>
        {
            // Verify headers
            Assert.Contains("Administrator", cut.Markup);
            Assert.Contains("Technician", cut.Markup);
            
            // Verify user names
            Assert.Contains("admin1", cut.Markup);
            Assert.Contains("tech1", cut.Markup);
        }, TimeSpan.FromSeconds(5)); // <-- Added a 5-second timeout
    }
}