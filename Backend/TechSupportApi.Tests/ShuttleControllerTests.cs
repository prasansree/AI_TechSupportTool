using Microsoft.AspNetCore.Mvc;
using Moq;
using TechSupportApi.Controllers;
using TechSupportApi.DTOs;
using TechSupportApi.Services;
using Xunit;

namespace TechSupportApi.Tests;

public class ShuttleControllerTests
{
    [Fact]
    public async Task GetByIdReturnsShuttleOrNotFound()
    {
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        var shuttle = new ShuttleMasterDto(1, "SHUTTLE-006", "v1.2.4", 93, null, 3791, true, null);
        var service = new Mock<IShuttleService>(MockBehavior.Strict);
        service.Setup(x => x.GetByIdAsync(1, token)).ReturnsAsync(shuttle);
        service.Setup(x => x.GetByIdAsync(99, token)).ReturnsAsync((ShuttleMasterDto?)null);
        var controller = new ShuttleController(service.Object);

        var found = await controller.GetById(1, token);
        Assert.Equal(shuttle, Assert.IsType<OkObjectResult>(found.Result).Value);
        Assert.IsType<NotFoundResult>((await controller.GetById(99, token)).Result);
        service.Verify(x => x.GetByIdAsync(1, token), Times.Once);
        service.Verify(x => x.GetByIdAsync(99, token), Times.Once);
    }

    [Fact]
    public async Task CreateReturnsCreatedAtShuttleDetails()
    {
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        var request = new CreateShuttleRequest { ShuttleCode = "SHUTTLE-009", BatteryHealth = 95 };
        var shuttle = new ShuttleMasterDto(3, request.ShuttleCode, null, 95, null, 0, true, null);
        var service = new Mock<IShuttleService>(MockBehavior.Strict);
        service.Setup(x => x.CreateAsync(request, token)).ReturnsAsync(shuttle);
        var controller = new ShuttleController(service.Object);

        var result = Assert.IsType<CreatedAtActionResult>((await controller.Create(request, token)).Result);

        Assert.Equal(201, result.StatusCode);
        Assert.Equal(nameof(ShuttleController.GetById), result.ActionName);
        Assert.Equal(shuttle.ShuttleId, result.RouteValues!["id"]);
        Assert.Equal(shuttle, result.Value);
        service.Verify(x => x.CreateAsync(request, token), Times.Once);
    }

    [Fact]
    public async Task DeleteReturnsNoContentOrNotFound()
    {
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        var service = new Mock<IShuttleService>(MockBehavior.Strict);
        service.Setup(x => x.DeleteAsync(3, token)).ReturnsAsync(true);
        service.Setup(x => x.DeleteAsync(99, token)).ReturnsAsync(false);
        var controller = new ShuttleController(service.Object);

        Assert.IsType<NoContentResult>(await controller.Delete(3, token));
        Assert.IsType<NotFoundResult>(await controller.Delete(99, token));
        service.Verify(x => x.DeleteAsync(3, token), Times.Once);
        service.Verify(x => x.DeleteAsync(99, token), Times.Once);
    }
}
