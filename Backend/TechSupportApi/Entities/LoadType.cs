namespace TechSupportApi.Entities;

public class LoadType
{
    public int LoadTypeId { get; set; }
    public required string LoadTypeName { get; set; }
    public ICollection<ShuttleTelemetry> Telemetry { get; set; } = new List<ShuttleTelemetry>();
}
