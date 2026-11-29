namespace TechSupportApi.Entities;

public class ShuttleTelemetry
{
    public long TelemetryId { get; set; }
    public long ShuttleId { get; set; }
    public long LocationId { get; set; }
    public decimal? TemperatureC { get; set; }
    public string? MotorStatus { get; set; }
    public string? AlarmStatus { get; set; }
    public int? BatteryLevel { get; set; }
    public int? LoadTypeId { get; set; }
    public decimal? LoadWeightKg { get; set; }
    public decimal? ShuttleSpeed { get; set; }
    public string? ShuttleDirection { get; set; }
    public decimal? MotorTemperatureC { get; set; }
    public string? DoorStatus { get; set; }
    public bool? EmergencyStopActivated { get; set; } = false;
    public DateTime LastPositionUpdate { get; set; }
    public string? CommunicationStatus { get; set; }
    public int? CommunicationSignalStrength { get; set; }
    public string? OperatingMode { get; set; }
    public int? HoursSinceLastMaintenance { get; set; }
    public decimal? TemperatureWarningLevel { get; set; }
    public string? ShuttleStatus { get; set; }
    public string? ErrorCode { get; set; }
    public DateTime? CreatedDate { get; set; }
    public ShuttleMaster Shuttle { get; set; } = null!;
    public LocationMaster Location { get; set; } = null!;
    public LoadType? LoadType { get; set; }
    public ErrorCode? Error { get; set; }
}
