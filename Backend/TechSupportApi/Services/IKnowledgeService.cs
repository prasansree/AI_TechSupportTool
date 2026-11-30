using TechSupportApi.DTOs;

namespace TechSupportApi.Services;

public interface IKnowledgeService
{
    Task<IReadOnlyList<KnowledgeDocumentDto>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Chunks the content, embeds every chunk and stores the document with its vectors.</summary>
    Task<KnowledgeIngestResultDto> IngestAsync(
        CreateKnowledgeDocumentRequest request, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(long id, CancellationToken cancellationToken);

    /// <summary>Returns the chunks closest to the query by cosine distance (smaller is closer).</summary>
    Task<IReadOnlyList<KnowledgeSearchResultDto>> SearchAsync(
        string query, int limit, CancellationToken cancellationToken);
}
