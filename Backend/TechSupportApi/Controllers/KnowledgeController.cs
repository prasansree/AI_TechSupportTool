using Microsoft.AspNetCore.Mvc;
using TechSupportApi.DTOs;
using TechSupportApi.Services;

namespace TechSupportApi.Controllers;

[ApiController]
[Route("api/knowledge")]
public sealed class KnowledgeController(IKnowledgeService service, ILogger<KnowledgeController> logger)
    : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List knowledge base documents")]
    [ProducesResponseType<IReadOnlyList<KnowledgeDocumentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<KnowledgeDocumentDto>>> List(CancellationToken cancellationToken) =>
        Ok(await service.ListAsync(cancellationToken));

    [HttpPost]
    [EndpointSummary("Add a document: it is chunked, embedded and stored for retrieval")]
    [ProducesResponseType<KnowledgeIngestResultDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<KnowledgeIngestResultDto>> Create(
        CreateKnowledgeDocumentRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
        {
            ModelState.AddModelError(nameof(request.Content), "Content must contain text.");
            return ValidationProblem(ModelState);
        }
        try
        {
            var result = await service.IngestAsync(request, cancellationToken);
            return Created($"/api/knowledge/{result.Document.DocumentId}", result);
        }
        catch (Exception ex) when (AiProviderErrors.IsProviderFailure(ex))
        {
            logger.LogError(ex, "The AI provider failed to embed document {Name}.", request.DocumentName);
            return AiProviderErrors.Unavailable(this);
        }
    }

    [HttpDelete("{id:long}")]
    [EndpointSummary("Delete a document and its chunks")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken) =>
        await service.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
