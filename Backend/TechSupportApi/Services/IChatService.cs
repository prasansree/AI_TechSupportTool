using TechSupportApi.DTOs;

namespace TechSupportApi.Services;

public interface IChatService
{
    /// <summary>
    /// Answers a tech-support question using live shuttle status, telemetry and alarms plus the most
    /// relevant knowledge base chunks.
    /// </summary>
    Task<ChatResponse> AskAsync(ChatRequest request, CancellationToken cancellationToken);
}
