namespace TechSupportApi.Entities;

public class ShuttleEvent
{
    public long EventId { get; set; }
    public long ShuttleId { get; set; }
    public string? ErrorCode { get; set; }
    public DateTime EventTimestamp { get; set; }
    public string? EventDescription { get; set; }
    public bool? ResolvedFlag { get; set; } = false;
    public DateTime? ResolvedTimestamp { get; set; }
    public DateTime? CreatedDate { get; set; }
    public ShuttleMaster Shuttle { get; set; } = null!;
    public ErrorCode? Error { get; set; }
}
