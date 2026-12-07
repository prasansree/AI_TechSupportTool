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

/// <summary>Latest reading of one shuttle plus its rule-based risk level (High, Medium or Low).</summary>
public sealed record DashboardShuttleDto(
    long ShuttleId,
    string ShuttleCode,
    string? ShuttleStatus,
    string AlarmStatus,
    int? BatteryLevel,
    decimal? MotorTemperatureC,
    int? SignalStrength,
    int? BatteryHealth,
    string Risk,
    DateTime LastReadingAt);

/// <summary>Fleet KPIs computed from the latest reading of every shuttle.</summary>
public sealed record DashboardDto(
    int ShuttleCount,
    int HighRiskCount,
    int MediumRiskCount,
    int LowRiskCount,
    int ActiveAlarmCount,
    double? AverageBatteryLevel,
    int CriticalBatteryThreshold,
    IReadOnlyList<DashboardShuttleDto> Shuttles);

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
