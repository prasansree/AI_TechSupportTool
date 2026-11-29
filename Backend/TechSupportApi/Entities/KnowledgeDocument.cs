namespace TechSupportApi.Entities;

public class KnowledgeDocument
{
    public long DocumentId { get; set; }
    public required string DocumentName { get; set; }
    public string? DocumentType { get; set; }
    public string? UploadedBy { get; set; }
    public DateTime? UploadedDate { get; set; }
    public ICollection<DocumentChunk> Chunks { get; set; } = new List<DocumentChunk>();
}
