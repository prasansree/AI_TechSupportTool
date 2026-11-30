using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TechSupportApi.DTOs;
using TechSupportApi.Entities;
using Xunit;

namespace TechSupportApi.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class ShuttleApiTests(ApiFixture api)
{
    [Fact]
    public async Task ShuttleLifecycleWorksAgainstPostgres()
    {
        var created = await api.Client.PostAsJsonAsync("/api/shuttles", new
        {
            shuttleCode = "IT-LIFECYCLE", firmwareVersion = "v1.0.0", batteryHealth = 90,
            totalOperationalHours = 12, activeFlag = true
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var shuttle = (await created.Content.ReadFromJsonAsync<ShuttleMasterDto>())!;
        Assert.Equal($"/api/shuttles/{shuttle.ShuttleId}", created.Headers.Location!.AbsolutePath);

        var list = (await api.Client.GetFromJsonAsync<ShuttleMasterDto[]>("/api/shuttles"))!;
        Assert.Contains(list, x => x.ShuttleCode == "IT-LIFECYCLE");

        var updated = await api.Client.PutAsJsonAsync($"/api/shuttles/{shuttle.ShuttleId}", new
        {
            shuttleCode = "IT-LIFECYCLE", batteryHealth = 55, totalOperationalHours = 99, activeFlag = false
        });
        var after = (await updated.Content.ReadFromJsonAsync<ShuttleMasterDto>())!;
        Assert.Equal(55, after.BatteryHealth);
        Assert.False(after.ActiveFlag);

        // The unique shuttle_code index surfaces as 409 through the real exception handler.
        var duplicate = await api.Client.PostAsJsonAsync("/api/shuttles", new { shuttleCode = "IT-LIFECYCLE" });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var invalid = await api.Client.PostAsJsonAsync("/api/shuttles", new { shuttleCode = "IT-BAD", batteryHealth = 101 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await api.Client.DeleteAsync($"/api/shuttles/{shuttle.ShuttleId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client.GetAsync($"/api/shuttles/{shuttle.ShuttleId}")).StatusCode);
    }

    [Fact]
    public async Task AlarmsListOnlyShuttlesWhoseLatestTelemetryReportsAnAlarm()
    {
        long recovered = 0, faulted = 0;
        await api.WithDbAsync(async db =>
        {
            foreach (var code in new[] { "E215", "E405" })
            {
                if (!await db.ErrorCodes.AnyAsync(x => x.Code == code))
                {
                    db.ErrorCodes.Add(new ErrorCode { Code = code, ErrorDescription = code, Severity = "Critical" });
                }
            }
            var location = new LocationMaster { LocationCode = "IT-LOC" };
            var recoveredShuttle = new ShuttleMaster { ShuttleCode = "IT-RECOVERED" };
            var faultedShuttle = new ShuttleMaster { ShuttleCode = "IT-FAULTED" };
            var t0 = new DateTime(2026, 11, 29, 8, 0, 0);
            db.Telemetry.AddRange(
                Reading(recoveredShuttle, location, t0, "Critical", "E215"),
                Reading(recoveredShuttle, location, t0.AddHours(1), "None", null),
                Reading(faultedShuttle, location, t0, "None", null),
                Reading(faultedShuttle, location, t0.AddHours(1), "Critical", "E405"));
            await db.SaveChangesAsync();
            recovered = recoveredShuttle.ShuttleId;
            faulted = faultedShuttle.ShuttleId;
        });

        var alarms = (await api.Client.GetFromJsonAsync<ShuttleAlarmDto[]>("/api/shuttles/alarms"))!;

        Assert.DoesNotContain(alarms, x => x.Shuttle.ShuttleId == recovered);
        var alarm = Assert.Single(alarms, x => x.Shuttle.ShuttleId == faulted);
        Assert.Equal("E405", alarm.Telemetry.ErrorCode);
    }

    private static ShuttleTelemetry Reading(
        ShuttleMaster shuttle, LocationMaster location, DateTime at, string alarm, string? error) =>
        new()
        {
            Shuttle = shuttle, Location = location, LastPositionUpdate = at, AlarmStatus = alarm,
            ErrorCode = error
        };
}
