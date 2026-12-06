using System.Net;
using System.Net.Http.Json;
using IndustrialPlanGenerator.Services.Contracts.Catalogs;
using IndustrialPlanGenerator.Web.Client.Services.UserAdminService;
using Moq;
using Moq.Protected;
using Xunit;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services;

/// <summary>
/// Tests for the catalogs partial of UserAdminService (GetShiftsAsync).
/// The HTTP transport is mocked, so the real service runs against a canned response.
/// </summary>
public class ClientCatalogServiceTests
{
    [Fact]
    public async Task GetShiftsAsync_ShouldReturnSuccessWithData()
    {
        // Arrange: Simulate the HttpMessageHandler
        var expectedShifts = new List<ShiftDto>
        {
            new ShiftDto(Guid.NewGuid(), "Morning", "06:00-14:00"),
            new ShiftDto(Guid.NewGuid(), "Evening", "14:00-22:00")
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
                Content = JsonContent.Create(expectedShifts)
            });

        var httpClient = new HttpClient(mockHttpHandler.Object)
        {
            BaseAddress = new Uri("http://localhost/")
        };

        var userAdminService = new UserAdminService(httpClient);

        // Act
        var result = await userAdminService.GetShiftsAsync();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data.Count);
        Assert.Equal("Morning", result.Data[0].Name);
        Assert.Equal("06:00-14:00", result.Data[0].Schedule);

        mockHttpHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.Method == HttpMethod.Get &&
                req.RequestUri!.ToString().Contains("/api/catalogs/shifts")
            ),
            ItExpr.IsAny<CancellationToken>()
        );
    }

    [Fact]
    public async Task GetShiftsAsync_WhenApiReturnsError_ShouldReturnFailureWithMessage()
    {
        // Arrange: The API responds with a ProblemDetails-style error
        var mockHttpHandler = new Mock<HttpMessageHandler>();
        mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.InternalServerError,
                Content = JsonContent.Create(new { detail = "Database unavailable." })
            });

        var httpClient = new HttpClient(mockHttpHandler.Object)
        {
            BaseAddress = new Uri("http://localhost/")
        };

        var userAdminService = new UserAdminService(httpClient);

        // Act
        var result = await userAdminService.GetShiftsAsync();

        // Assert: No exception is thrown; the failure travels inside ServiceResult
        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal("Database unavailable.", result.ErrorMessage);
    }
}
