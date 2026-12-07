using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using Moq.EntityFrameworkCore;
using TechSupportApi.Controllers;
using TechSupportApi.Data;
using TechSupportApi.DTOs;
using TechSupportApi.Entities;
using TechSupportApi.Services;
using Xunit;

namespace TechSupportApi.Tests;

public class ReportTests
{
    private static readonly ShuttleMaster Shuttle1 = new() { ShuttleId = 1, ShuttleCode = "SHUTTLE-001" };
    private static readonly ShuttleMaster Shuttle2 = new() { ShuttleId = 2, ShuttleCode = "SHUTTLE-002" };
    private static readonly ErrorCode Overheat =
        new() { Code = "E-101", ErrorDescription = "Motor overheating", Severity = "High" };

    private static ShuttleTelemetry Reading(
        long id, ShuttleMaster shuttle, DateTime at, string? alarm, decimal temperature, int battery,
        ErrorCode? error = null) =>
        new()
        {
            TelemetryId = id, ShuttleId = shuttle.ShuttleId, Shuttle = shuttle, LastPositionUpdate = at,
            AlarmStatus = alarm, TemperatureC = temperature, BatteryLevel = battery, ShuttleSpeed = 1,
            ErrorCode = error?.Code, Error = error
        };

    private static ReportService CreateService()
    {
        var day = new DateTime(2026, 11, 29, 12, 0, 0);
        var telemetry = new List<ShuttleTelemetry>
        {
            Reading(1, Shuttle1, day, "None", 30, 90),
            Reading(2, Shuttle1, day.AddHours(1), "OVERHEAT", 80, 80, Overheat),
            Reading(3, Shuttle1, day.AddHours(2), "  ", 40, 70),
            Reading(4, Shuttle2, day.AddDays(-5), "JAM", 50, 60)
        };
        var db = new Mock<WarehouseDbContext>(new DbContextOptions<WarehouseDbContext>());
        db.Setup(x => x.Telemetry).ReturnsDbSet(telemetry);
        db.Setup(x => x.Shuttles).ReturnsDbSet(new List<ShuttleMaster> { Shuttle2, Shuttle1 });
        return new ReportService(db.Object);
    }

    [Fact]
    public async Task AlarmReportSkipsBlankAndNoneAlarmsAndAppliesFilters()
    {
        var service = CreateService();

        var all = await service.GetAlarmReportAsync(null, null, null, 10, CancellationToken.None);
        Assert.Equal(new long[] { 2, 4 }, all.Select(x => x.TelemetryId));
        var overheat = all[0];
        Assert.Equal("SHUTTLE-001", overheat.ShuttleCode);
        Assert.Equal("Motor overheating", overheat.ErrorDescription);
        Assert.Equal("High", overheat.Severity);

        var recent = await service.GetAlarmReportAsync(
            null, new DateTime(2026, 11, 29), null, 10, CancellationToken.None);
        Assert.Equal(2, Assert.Single(recent).TelemetryId);
        var shuttle2 = await service.GetAlarmReportAsync(2, null, null, 10, CancellationToken.None);
        Assert.Equal(4, Assert.Single(shuttle2).TelemetryId);
        Assert.Single(await service.GetAlarmReportAsync(null, null, null, 1, CancellationToken.None));
    }

    [Fact]
    public async Task TelemetrySummaryAggregatesPerShuttleAndIncludesIdleShuttles()
    {
        var service = CreateService();

        var summary = await service.GetTelemetrySummaryAsync(
            null, new DateTime(2026, 11, 29), null, CancellationToken.None);

        Assert.Equal(new[] { "SHUTTLE-001", "SHUTTLE-002" }, summary.Select(x => x.ShuttleCode));
        var first = summary[0];
        Assert.Equal(3, first.ReadingCount);
        Assert.Equal(1, first.AlarmCount);
        Assert.Equal(80m, first.MaxTemperatureC);
        Assert.Equal(80d, first.AverageBatteryLevel);
        Assert.Equal(new DateTime(2026, 11, 29, 14, 0, 0), first.LastReadingAt);
        var idle = summary[1];
        Assert.Equal(0, idle.ReadingCount);
        Assert.Null(idle.AverageTemperatureC);
    }

    [Fact]
    public async Task DashboardUsesLatestReadingPerShuttleAndClassifiesRisk()
    {
        var service = CreateService();

        var dashboard = await service.GetDashboardAsync(CancellationToken.None);

        Assert.Equal(2, dashboard.ShuttleCount);
        Assert.Equal(new[] { "SHUTTLE-001", "SHUTTLE-002" }, dashboard.Shuttles.Select(x => x.ShuttleCode));
        // SHUTTLE-001 latest reading is #3 (blank alarm, 70% battery); SHUTTLE-002 only has a "JAM" alarm.
        Assert.Equal("None", dashboard.Shuttles[0].AlarmStatus);
        Assert.Equal("Low", dashboard.Shuttles[0].Risk);
        Assert.Equal("Medium", dashboard.Shuttles[1].Risk);
        Assert.Equal(1, dashboard.LowRiskCount);
        Assert.Equal(1, dashboard.MediumRiskCount);
        Assert.Equal(0, dashboard.HighRiskCount);
        Assert.Equal(1, dashboard.ActiveAlarmCount);
        Assert.Equal(65d, dashboard.AverageBatteryLevel);
    }

    [Fact]
    public async Task TelemetryReadingsAreNewestFirstForOneShuttle()
    {
        var service = CreateService();

        var readings = await service.GetTelemetryReadingsAsync(1, null, null, 2, CancellationToken.None);

        Assert.Equal(new long[] { 3, 2 }, readings.Select(x => x.TelemetryId));
    }

    [Fact]
    public async Task ControllerRejectsInvertedDateRangeAndPassesFiltersToService()
    {
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        var from = new DateTime(2026, 11, 1);
        var to = new DateTime(2026, 11, 30);
        var items = new List<AlarmReportItemDto>();
        var service = new Mock<IReportService>(MockBehavior.Strict);
        service.Setup(x => x.GetAlarmReportAsync(3, from, to, 50, token)).ReturnsAsync(items);
        var controller = new ReportController(service.Object);

        var ok = await controller.GetAlarms(3, from, to, token, 50);
        Assert.Same(items, Assert.IsType<OkObjectResult>(ok.Result).Value);
        var bad = await controller.GetAlarms(3, to, from, token);
        Assert.IsType<ValidationProblemDetails>(Assert.IsType<ObjectResult>(bad.Result).Value);
        service.Verify(x => x.GetAlarmReportAsync(It.IsAny<long?>(), It.IsAny<DateTime?>(),
            It.IsAny<DateTime?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
