using System.Net;
using System.Net.Http.Json;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Web.Client.Services.UserAdminService;
using Moq;
using Moq.Protected;
using Xunit;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services;

public class ClientLineServiceTests
{
    [Fact]
    public async Task GetLinesAsync_ShouldReturnSuccessWithData()
    {
        // Arrange
        var expectedLines = new List<LineSummaryDto>
        {
            new LineSummaryDto(Guid.NewGuid(), "Line 1", "Process A", 5),
            new LineSummaryDto(Guid.NewGuid(), "Line 2", "Process B", 3)
        };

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
                Content = JsonContent.Create(expectedLines)
            });

        var httpClient = new HttpClient(mockHttpHandler.Object)
        {
            BaseAddress = new Uri("http://localhost/")
        };

        var userAdminService = new UserAdminService(httpClient);

        // Act
        var result = await userAdminService.GetLinesAsync();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data.Count);
        Assert.Equal("Line 1", result.Data[0].Name);
    }
}