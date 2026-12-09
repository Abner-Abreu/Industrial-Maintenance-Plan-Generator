using System.Net;
using System.Net.Http.Json;
using IndustrialPlanGenerator.Services.Contracts.Common;
using IndustrialPlanGenerator.Services.Contracts.Users;
using IndustrialPlanGenerator.Web.Client.Services.UserAdminService;
using Moq;
using Moq.Protected;
using Xunit;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services;

public class ClientUserServiceTests
{
    [Fact]
    public async Task GetUsersAsync_ShouldBuildCorrectUrlWithParameters()
    {
        // Arrange: Simulamos el HttpMessageHandler
        var mockHttpHandler = new Mock<HttpMessageHandler>();
        mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = JsonContent.Create(new PagedResult<UserSummaryDto>(new List<UserSummaryDto>(), 1, 20, 0))
            });

        var httpClient = new HttpClient(mockHttpHandler.Object)
        {
            BaseAddress = new Uri("http://localhost/")
        };

        var userAdminService = new UserAdminService(httpClient);

        // Act
        await userAdminService.GetUsersAsync(role: "Operator", page: 2, size: 10);

        // Assert
        mockHttpHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.Method == HttpMethod.Get &&
                req.RequestUri!.ToString().Contains("/api/users?page=2&pageSize=10&role=Operator")
            ),
            ItExpr.IsAny<CancellationToken>()
        );
    }
}