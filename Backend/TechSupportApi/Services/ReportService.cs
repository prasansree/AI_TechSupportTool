using Microsoft.EntityFrameworkCore;
using TechSupportApi.Data;
using TechSupportApi.DTOs;
using TechSupportApi.Entities;

namespace TechSupportApi.Services;

public sealed class ReportService(WarehouseDbContext db) : IReportService
{
    private const int CriticalBattery = 20;
    private const int LowBattery = 30;
    private const int WeakSignal = 40;

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken)
    {
        var telemetry = db.Telemetry.AsNoTracking();
        var latest = await telemetry
            .Where(t => t.TelemetryId == telemetry
                .Where(x => x.ShuttleId == t.ShuttleId)
                .OrderByDescending(x => x.LastPositionUpdate)
                .ThenByDescending(x => x.TelemetryId)
                .Select(x => x.TelemetryId)
                .First())
            .Select(t => new
            {
                t.ShuttleId, t.Shuttle.ShuttleCode, t.Shuttle.BatteryHealth, t.ShuttleStatus, t.AlarmStatus,
                t.BatteryLevel, t.MotorTemperatureC, t.TemperatureWarningLevel, t.EmergencyStopActivated,
                t.CommunicationSignalStrength, t.LastPositionUpdate
            })
            .ToListAsync(cancellationToken);

        var shuttles = latest
            .OrderBy(t => t.ShuttleCode)
            .Select(t =>
            {
                var alarm = string.IsNullOrWhiteSpace(t.AlarmStatus) ? "None" : t.AlarmStatus.Trim();
                var risk = ClassifyRisk(
                    alarm, t.ShuttleStatus, t.BatteryLevel, t.EmergencyStopActivated == true,
                    t.CommunicationSignalStrength, t.MotorTemperatureC, t.TemperatureWarningLevel);
                return new DashboardShuttleDto(
                    t.ShuttleId, t.ShuttleCode, t.ShuttleStatus, alarm, t.BatteryLevel, t.MotorTemperatureC,
                    t.CommunicationSignalStrength, t.BatteryHealth, risk, t.LastPositionUpdate);
            })
            .ToArray();

        var batteries = shuttles.Where(s => s.BatteryLevel is not null).ToArray();
        return new DashboardDto(
            shuttles.Length,
            shuttles.Count(s => s.Risk == "High"),
            shuttles.Count(s => s.Risk == "Medium"),
            shuttles.Count(s => s.Risk == "Low"),
            shuttles.Count(s => !s.AlarmStatus.Equals("None", StringComparison.OrdinalIgnoreCase)),
            batteries.Length == 0 ? null : batteries.Average(s => s.BatteryLevel!.Value),
            CriticalBattery,
            shuttles);
    }

    private static string ClassifyRisk(
        string alarm, string? status, int? battery, bool emergencyStop, int? signal,
        decimal? motorTemperature, decimal? temperatureWarning)
    {
        if (emergencyStop ||
            alarm.Equals("Critical", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(status, "Error", StringComparison.OrdinalIgnoreCase) ||
            battery <= CriticalBattery)
        {
            return "High";
        }
        if (!alarm.Equals("None", StringComparison.OrdinalIgnoreCase) ||
            battery <= LowBattery ||
            signal < WeakSignal ||
            (motorTemperature is not null && temperatureWarning is not null && motorTemperature >= temperatureWarning))
        {
            return "Medium";
        }
        return "Low";
    }

    public async Task<IReadOnlyList<AlarmReportItemDto>> GetAlarmReportAsync(
        long? shuttleId, DateTime? from, DateTime? to, int limit, CancellationToken cancellationToken) =>
        await Filter(db.Telemetry.AsNoTracking(), shuttleId, from, to)
            .Where(t => t.AlarmStatus != null && t.AlarmStatus.Trim() != "" &&
                t.AlarmStatus.Trim().ToLower() != "none")
            .OrderByDescending(t => t.LastPositionUpdate)
            .ThenByDescending(t => t.TelemetryId)
            .Take(limit)
            .Select(t => new AlarmReportItemDto(
                t.TelemetryId, t.ShuttleId, t.Shuttle.ShuttleCode, t.AlarmStatus!, t.ErrorCode,
                t.Error == null ? null : t.Error.ErrorDescription,
                t.Error == null ? null : t.Error.Severity,
                t.ShuttleStatus, t.TemperatureC, t.BatteryLevel, t.LastPositionUpdate))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TelemetrySummaryDto>> GetTelemetrySummaryAsync(
        long? shuttleId, DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        var readings = Filter(db.Telemetry.AsNoTracking(), shuttleId, from, to);
        var stats = (await readings
            .GroupBy(t => t.ShuttleId)
            .Select(g => new
            {
                ShuttleId = g.Key,
                Count = g.Count(),
                AvgTemperature = g.Average(t => t.TemperatureC),
                MaxTemperature = g.Max(t => t.TemperatureC),
                AvgBattery = g.Average(t => t.BatteryLevel),
                AvgSpeed = g.Average(t => t.ShuttleSpeed),
                LastReading = g.Max(t => t.LastPositionUpdate)
            })
            .ToListAsync(cancellationToken)).ToDictionary(x => x.ShuttleId);
        var alarmCounts = (await readings
            .Where(t => t.AlarmStatus != null && t.AlarmStatus.Trim() != "" &&
                t.AlarmStatus.Trim().ToLower() != "none")
            .GroupBy(t => t.ShuttleId)
            .Select(g => new { ShuttleId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken)).ToDictionary(x => x.ShuttleId, x => x.Count);

        var shuttles = db.Shuttles.AsNoTracking();
        if (shuttleId is not null)
        {
            shuttles = shuttles.Where(s => s.ShuttleId == shuttleId);
        }
        return (await shuttles.OrderBy(s => s.ShuttleCode).ToListAsync(cancellationToken))
            .Select(s => stats.TryGetValue(s.ShuttleId, out var x)
                ? new TelemetrySummaryDto(
                    s.ShuttleId, s.ShuttleCode, x.Count, alarmCounts.GetValueOrDefault(s.ShuttleId),
                    x.AvgTemperature, x.MaxTemperature, x.AvgBattery, x.AvgSpeed, x.LastReading)
                : new TelemetrySummaryDto(s.ShuttleId, s.ShuttleCode, 0, 0, null, null, null, null, null))
            .ToArray();
    }

    public async Task<IReadOnlyList<ShuttleTelemetryDto>> GetTelemetryReadingsAsync(
        long shuttleId, DateTime? from, DateTime? to, int limit, CancellationToken cancellationToken)
    {
        var readings = await Filter(db.Telemetry.AsNoTracking(), shuttleId, from, to)
            .OrderByDescending(t => t.LastPositionUpdate)
            .ThenByDescending(t => t.TelemetryId)
            .Take(limit)
            .ToListAsync(cancellationToken);
        return readings.Select(t => t.ToDto()).ToArray();
    }

    // Telemetry timestamps are "timestamp without time zone", which Npgsql only accepts as Unspecified.
    private static IQueryable<ShuttleTelemetry> Filter(
        IQueryable<ShuttleTelemetry> query, long? shuttleId, DateTime? from, DateTime? to)
    {
        if (shuttleId is not null)
        {
            query = query.Where(t => t.ShuttleId == shuttleId);
        }
        if (from is { } start)
        {
            var unspecified = DateTime.SpecifyKind(start, DateTimeKind.Unspecified);
            query = query.Where(t => t.LastPositionUpdate >= unspecified);
        }
        if (to is { } end)
        {
            var unspecified = DateTime.SpecifyKind(end, DateTimeKind.Unspecified);
            query = query.Where(t => t.LastPositionUpdate <= unspecified);
        }
        return query;
    }
}
