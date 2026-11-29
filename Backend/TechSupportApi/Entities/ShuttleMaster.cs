namespace TechSupportApi.Entities;

public class ShuttleMaster
{
    public long ShuttleId { get; set; }
    public required string ShuttleCode { get; set; }
    public string? FirmwareVersion { get; set; }
    public int? BatteryHealth { get; set; }
    public DateOnly? LastMaintenanceDate { get; set; }
    public int? TotalOperationalHours { get; set; } = 0;
    public bool? ActiveFlag { get; set; } = true;
    public DateTime? CreatedDate { get; set; }
    public ICollection<ShuttleTelemetry> Telemetry { get; set; } = new List<ShuttleTelemetry>();
    public ICollection<ShuttleEvent> Events { get; set; } = new List<ShuttleEvent>();
}
