namespace TechSupportApi.Entities;

public class CurrentShuttleStatus
{
    public required string ShuttleCode { get; set; }
    public required string LocationCode { get; set; }
    public decimal? TemperatureC { get; set; }
    public string? MotorStatus { get; set; }
    public string? AlarmStatus { get; set; }
    public int? BatteryLevel { get; set; }
    public decimal? ShuttleSpeed { get; set; }
    public string? ShuttleDirection { get; set; }
    public string? ShuttleStatus { get; set; }
    public string? CommunicationStatus { get; set; }
    public DateTime LastPositionUpdate { get; set; }
}
