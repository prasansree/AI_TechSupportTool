using Microsoft.EntityFrameworkCore;
using TechSupportApi.Data;
using TechSupportApi.DTOs;
using TechSupportApi.Entities;

namespace TechSupportApi.Services;

public sealed class ReportService(WarehouseDbContext db) : IReportService
{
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
