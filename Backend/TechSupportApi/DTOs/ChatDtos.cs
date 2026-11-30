using System.ComponentModel.DataAnnotations;

namespace TechSupportApi.DTOs;

public sealed record CreateKnowledgeDocumentRequest
{
    [Required, MaxLength(500)]
    public required string DocumentName { get; init; }
    [MaxLength(50)]
    public string? DocumentType { get; init; }
    [MaxLength(100)]
    public string? UploadedBy { get; init; }
    [Required, MaxLength(500_000)]
    public required string Content { get; init; }
}

public sealed record KnowledgeIngestResultDto(KnowledgeDocumentDto Document, int ChunkCount);

public sealed record KnowledgeSearchResultDto(long DocumentId, string DocumentName, string ChunkText, double Distance);

public sealed record ChatMessageDto
{
    /// <summary>"user" or "assistant"; other roles are ignored.</summary>
    [Required]
    public required string Role { get; init; }
    [Required, MaxLength(8000)]
    public required string Content { get; init; }
}

public sealed record ChatRequest
{
    [Required, MaxLength(2000)]
    public required string Message { get; init; }
    [MaxLength(20)]
    public IReadOnlyList<ChatMessageDto>? History { get; init; }
}

public sealed record ChatSourceDto(long DocumentId, string DocumentName, string Excerpt, double Distance);

/// <param name="Shuttles">Shuttle codes whose live data was included as context.</param>
public sealed record ChatResponse(string Answer, IReadOnlyList<ChatSourceDto> Sources, IReadOnlyList<string> Shuttles);
