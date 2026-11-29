using Pgvector;

namespace TechSupportApi.Entities;

public class DocumentChunk
{
    public long ChunkId { get; set; }
    public long DocumentId { get; set; }
    public required string ChunkText { get; set; }
    public Vector? Embedding { get; set; }
    public DateTime? CreatedDate { get; set; }
    public KnowledgeDocument Document { get; set; } = null!;
}
