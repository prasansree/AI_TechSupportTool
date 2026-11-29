using System.ComponentModel.DataAnnotations;

namespace TechSupportApi.DTOs;

/// <summary>Values for creating a shuttle; generated identifiers and dates are assigned by the database.</summary>
public sealed record CreateShuttleRequest
{
    [Required, MaxLength(50)]
    public required string ShuttleCode { get; init; }
    [MaxLength(30)]
    public string? FirmwareVersion { get; init; }
    [Range(0, 100)]
    public int? BatteryHealth { get; init; }
    public DateOnly? LastMaintenanceDate { get; init; }
    public int? TotalOperationalHours { get; init; } = 0;
    public bool? ActiveFlag { get; init; } = true;
}

/// <summary>Replacement values for all editable shuttle fields; omitted nullable fields become null.</summary>
public sealed record UpdateShuttleRequest
{
    [Required, MaxLength(50)]
    public required string ShuttleCode { get; init; }
    [MaxLength(30)]
    public string? FirmwareVersion { get; init; }
    [Range(0, 100)]
    public int? BatteryHealth { get; init; }
    public DateOnly? LastMaintenanceDate { get; init; }
    public int? TotalOperationalHours { get; init; }
    public bool? ActiveFlag { get; init; }
}

/// <summary>A shuttle with the latest telemetry reporting an alarm.</summary>
public sealed record ShuttleAlarmDto(ShuttleMasterDto Shuttle, ShuttleTelemetryDto Telemetry);
