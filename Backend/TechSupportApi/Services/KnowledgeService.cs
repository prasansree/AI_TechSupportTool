using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using TechSupportApi.Data;
using TechSupportApi.DTOs;
using TechSupportApi.Entities;
using TechSupportApi.Services.Ai;

namespace TechSupportApi.Services;

public sealed class KnowledgeService(
    WarehouseDbContext db, IEmbeddingGenerator<string, Embedding<float>> embeddings) : IKnowledgeService
{
    private const int EmbeddingBatchSize = 16;

    public async Task<IReadOnlyList<KnowledgeDocumentDto>> ListAsync(CancellationToken cancellationToken)
    {
        var documents = await db.KnowledgeDocuments.AsNoTracking()
            .OrderByDescending(x => x.DocumentId).ToListAsync(cancellationToken);
        return documents.Select(x => x.ToDto()).ToArray();
    }

    public async Task<KnowledgeIngestResultDto> IngestAsync(
        CreateKnowledgeDocumentRequest request, CancellationToken cancellationToken)
    {
        var texts = TextChunker.Split(request.Content);
        if (texts.Count == 0)
        {
            throw new ArgumentException("Content must contain text.", nameof(request));
        }

        var vectors = new List<Vector>(texts.Count);
        for (var offset = 0; offset < texts.Count; offset += EmbeddingBatchSize)
        {
            var batch = texts.Skip(offset).Take(EmbeddingBatchSize).ToArray();
            var generated = await embeddings.GenerateAsync(batch, cancellationToken: cancellationToken);
            vectors.AddRange(generated.Select(e => ToVector(e.Vector)));
        }

        var document = new KnowledgeDocument
        {
            DocumentName = request.DocumentName,
            DocumentType = request.DocumentType,
            UploadedBy = request.UploadedBy,
            Chunks = texts.Select((text, i) => new DocumentChunk { ChunkText = text, Embedding = vectors[i] }).ToList()
        };
        db.KnowledgeDocuments.Add(document);
        await db.SaveChangesAsync(cancellationToken);
        return new KnowledgeIngestResultDto(document.ToDto(), texts.Count);
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken) =>
        await db.KnowledgeDocuments.Where(x => x.DocumentId == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<IReadOnlyList<KnowledgeSearchResultDto>> SearchAsync(
        string query, int limit, CancellationToken cancellationToken)
    {
        var generated = await embeddings.GenerateAsync([query], cancellationToken: cancellationToken);
        var queryVector = ToVector(generated.Single().Vector);
        return await db.DocumentChunks.AsNoTracking()
            .Where(c => c.Embedding != null)
            .OrderBy(c => c.Embedding!.CosineDistance(queryVector))
            .Take(limit)
            .Select(c => new KnowledgeSearchResultDto(
                c.DocumentId, c.Document.DocumentName, c.ChunkText, c.Embedding!.CosineDistance(queryVector)))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Fits an embedding to the vector(1536) column. Zero padding leaves cosine distance unchanged, so
    /// smaller models (for example 768-dimension nomic-embed-text) work; larger ones cannot be stored.
    /// </summary>
    public static Vector ToVector(ReadOnlyMemory<float> embedding)
    {
        if (embedding.Length > AiOptions.EmbeddingDimensions)
        {
            throw new InvalidOperationException(
                $"The embedding model returned {embedding.Length} dimensions; at most " +
                $"{AiOptions.EmbeddingDimensions} are supported.");
        }
        var values = new float[AiOptions.EmbeddingDimensions];
        embedding.Span.CopyTo(values);
        return new Vector(values);
    }
}
