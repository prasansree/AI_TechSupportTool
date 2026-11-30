using System.ClientModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.SemanticKernel;
using TechSupportApi.DTOs;
using TechSupportApi.Services;

namespace TechSupportApi.Controllers;

[ApiController]
[Route("api/chat")]
public sealed class ChatController(IChatService service, ILogger<ChatController> logger) : ControllerBase
{
    [HttpPost]
    [EndpointSummary("Ask the tech support assistant about shuttles, alarms and procedures")]
    [ProducesResponseType<ChatResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ChatResponse>> Ask(ChatRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await service.AskAsync(request, cancellationToken));
        }
        catch (Exception ex) when (AiProviderErrors.IsProviderFailure(ex))
        {
            logger.LogError(ex, "The AI provider failed to answer a chat request.");
            return AiProviderErrors.Unavailable(this);
        }
    }
}

internal static class AiProviderErrors
{
    public static bool IsProviderFailure(Exception ex) =>
        ex is HttpRequestException or HttpOperationException or ClientResultException or TaskCanceledException
            && ex is not OperationCanceledException { CancellationToken.IsCancellationRequested: true };

    public static ObjectResult Unavailable(ControllerBase controller) =>
        controller.Problem(
            title: "AI provider unavailable",
            detail: "The chat or embedding model did not respond. Check that Ollama is running and the models are " +
                "pulled, or that the Azure OpenAI settings are valid.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
}
