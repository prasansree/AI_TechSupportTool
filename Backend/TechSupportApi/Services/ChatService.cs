using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using TechSupportApi.Data;
using TechSupportApi.DTOs;
using TechSupportApi.Services.Ai;

namespace TechSupportApi.Services;

public sealed class ChatService(
    WarehouseDbContext db,
    IShuttleService shuttles,
    IReportService reports,
    IKnowledgeService knowledge,
    IChatCompletionService chat,
    AiOptions options,
    ILogger<ChatService> logger) : IChatService
{
    private const int MaxFleetRows = 50;
    private const int ExcerptLength = 240;

    public async Task<ChatResponse> AskAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        var history = (request.History ?? [])
            .Where(m => (m.Role is "user" or "assistant") && !string.IsNullOrWhiteSpace(m.Content))
            .ToList();
        var codes = ChatPrompt.ExtractShuttleCodes(
            history.Where(m => m.Role == "user").Select(m => m.Content).Append(request.Message).Reverse());

        // The database context is not thread-safe, so the lookups run one after another.
        var fleet = (await db.CurrentShuttleStatuses.AsNoTracking()
            .OrderBy(x => x.ShuttleCode).Take(MaxFleetRows).ToListAsync(cancellationToken))
            .Select(x => x.ToDto()).ToArray();
        var alarms = await shuttles.GetAlarmsAsync(cancellationToken);
        var focused = await LoadFocusAsync(codes, cancellationToken);
        var candidates = await knowledge.SearchAsync(request.Message, options.RetrievedChunks, cancellationToken);
        var excerpts = candidates.Where(x => x.Distance <= options.MaxDistance).ToArray();
        logger.LogInformation(
            "Knowledge search (limit {Limit}) found {Found} chunks ({Used} within distance {Max}); closest {Closest}",
            options.RetrievedChunks, candidates.Count, excerpts.Length, options.MaxDistance,
            candidates.Select(x => x.Distance).DefaultIfEmpty(double.NaN).Min());

        // Phi-class models often ignore long system messages, so the context is repeated in the final user turn.
        var context = ChatPrompt.BuildContext(fleet, alarms, focused, excerpts);
        var conversation = new ChatHistory($"{ChatPrompt.Instructions}\n\n{context}");
        foreach (var message in history)
        {
            if (message.Role == "user")
            {
                conversation.AddUserMessage(message.Content);
            }
            else
            {
                conversation.AddAssistantMessage(message.Content);
            }
        }
        conversation.AddUserMessage(
            $"{ChatPrompt.Instructions}\n\n{context}\n\nQUESTION: {request.Message}");

        var reply = await chat.GetChatMessageContentAsync(
            conversation, new OpenAIPromptExecutionSettings { Temperature = 0.2 }, cancellationToken: cancellationToken);

        var sources = excerpts.Select(x => new ChatSourceDto(
            x.DocumentId, x.DocumentName,
            x.ChunkText.Length <= ExcerptLength ? x.ChunkText : x.ChunkText[..ExcerptLength] + "…", x.Distance)).ToArray();
        return new ChatResponse(
            reply.Content?.Trim() ?? "", sources, focused.Select(x => x.Shuttle.ShuttleCode).ToArray());
    }

    private async Task<IReadOnlyList<ShuttleFocus>> LoadFocusAsync(
        IReadOnlyList<string> codes, CancellationToken cancellationToken)
    {
        var result = new List<ShuttleFocus>();
        foreach (var code in codes)
        {
            var shuttle = await db.Shuttles.AsNoTracking()
                .SingleOrDefaultAsync(x => x.ShuttleCode == code, cancellationToken);
            if (shuttle is null)
            {
                continue;
            }
            var telemetry = await reports.GetTelemetryReadingsAsync(shuttle.ShuttleId, null, null, 5, cancellationToken);
            var events = await db.Events.AsNoTracking()
                .Where(x => x.ShuttleId == shuttle.ShuttleId && x.ResolvedFlag != true)
                .OrderByDescending(x => x.EventTimestamp).Take(5).ToListAsync(cancellationToken);
            result.Add(new ShuttleFocus(shuttle.ToDto(), telemetry, events.Select(x => x.ToDto()).ToArray()));
        }
        return result;
    }
}
