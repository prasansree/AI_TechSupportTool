using Microsoft.EntityFrameworkCore;
using Moq;
using Moq.EntityFrameworkCore;
using TechSupportApi.Data;
using TechSupportApi.DTOs;
using TechSupportApi.Entities;
using TechSupportApi.Services;
using Xunit;

namespace TechSupportApi.Tests;

public class ShuttleServiceTests
{
    [Fact]
    public async Task GetAllReturnsOrderedShuttleDtosFromMockData()
    {
        var shuttles = new List<ShuttleMaster>
        {
            new() { ShuttleId = 2, ShuttleCode = "SHUTTLE-008", BatteryHealth = 96 },
            new() { ShuttleId = 1, ShuttleCode = "SHUTTLE-006", BatteryHealth = 93 }
        };
        var db = new Mock<WarehouseDbContext>(new DbContextOptions<WarehouseDbContext>());
        db.Setup(x => x.Shuttles).ReturnsDbSet(shuttles);
        var service = new ShuttleService(db.Object);

        var result = await service.GetAllAsync(CancellationToken.None);

        Assert.Collection(result,
            first =>
            {
                Assert.Equal(1, first.ShuttleId);
                Assert.Equal("SHUTTLE-006", first.ShuttleCode);
                Assert.Equal(93, first.BatteryHealth);
            },
            second =>
            {
                Assert.Equal(2, second.ShuttleId);
                Assert.Equal("SHUTTLE-008", second.ShuttleCode);
                Assert.Equal(96, second.BatteryHealth);
            });
        db.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateReplacesEditableFieldsAndDoesNotSaveMissingShuttle()
    {
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        var created = new DateTime(2026, 11, 28, 12, 0, 0);
        var shuttle = new ShuttleMaster
        {
            ShuttleId = 1, ShuttleCode = "SHUTTLE-006", FirmwareVersion = "v1.2.4",
            BatteryHealth = 93, LastMaintenanceDate = new DateOnly(2026, 11, 26),
            TotalOperationalHours = 3791, ActiveFlag = true, CreatedDate = created
        };
        var db = new Mock<WarehouseDbContext>(new DbContextOptions<WarehouseDbContext>());
        db.Setup(x => x.Shuttles).ReturnsDbSet(new List<ShuttleMaster> { shuttle });
        db.Setup(x => x.SaveChangesAsync(token)).ReturnsAsync(1);
        var service = new ShuttleService(db.Object);
        var request = new UpdateShuttleRequest { ShuttleCode = "UPDATED", ActiveFlag = false };

        var result = await service.UpdateAsync(1, request, token);

        Assert.NotNull(result);
        Assert.Equal(1, result.ShuttleId);
        Assert.Equal("UPDATED", result.ShuttleCode);
        Assert.False(result.ActiveFlag);
        Assert.Null(result.FirmwareVersion);
        Assert.Null(result.BatteryHealth);
        Assert.Null(result.LastMaintenanceDate);
        Assert.Null(result.TotalOperationalHours);
        Assert.Equal(created, result.CreatedDate);
        Assert.Equal("UPDATED", shuttle.ShuttleCode);
        Assert.False(shuttle.ActiveFlag);
        Assert.Null(await service.UpdateAsync(99, request, token));
        db.Verify(x => x.SaveChangesAsync(token), Times.Once);
    }
}
