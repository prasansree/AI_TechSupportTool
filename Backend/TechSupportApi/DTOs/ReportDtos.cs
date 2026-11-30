namespace TechSupportApi.DTOs;

/// <summary>One telemetry reading that reported an alarm, with its error code details.</summary>
public sealed record AlarmReportItemDto(
    long TelemetryId,
    long ShuttleId,
    string ShuttleCode,
    string AlarmStatus,
    string? ErrorCode,
    string? ErrorDescription,
    string? Severity,
    string? ShuttleStatus,
    decimal? TemperatureC,
    int? BatteryLevel,
    DateTime Timestamp);

/// <summary>Aggregated telemetry for one shuttle over the requested period.</summary>
public sealed record TelemetrySummaryDto(
    long ShuttleId,
    string ShuttleCode,
    int ReadingCount,
    int AlarmCount,
    decimal? AverageTemperatureC,
    decimal? MaxTemperatureC,
    double? AverageBatteryLevel,
    decimal? AverageSpeed,
    DateTime? LastReadingAt);
