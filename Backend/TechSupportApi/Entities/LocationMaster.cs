namespace TechSupportApi.Entities;

public class LocationMaster
{
    public long LocationId { get; set; }
    public required string LocationCode { get; set; }
    public string? ZoneCode { get; set; }
    public int? AisleNo { get; set; }
    public int? LevelNo { get; set; }
    public DateTime? CreatedDate { get; set; }
    public ICollection<ShuttleTelemetry> Telemetry { get; set; } = new List<ShuttleTelemetry>();
}
