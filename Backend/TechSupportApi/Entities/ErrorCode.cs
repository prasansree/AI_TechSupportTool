namespace TechSupportApi.Entities;

public class ErrorCode
{
    public required string Code { get; set; }
    public required string ErrorDescription { get; set; }
    public string? Severity { get; set; }
    public DateTime? CreatedDate { get; set; }
    public ICollection<ShuttleTelemetry> Telemetry { get; set; } = new List<ShuttleTelemetry>();
    public ICollection<ShuttleEvent> Events { get; set; } = new List<ShuttleEvent>();
}
