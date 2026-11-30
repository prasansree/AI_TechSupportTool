using TechSupportApi.DTOs;
using TechSupportApi.Services;
using TechSupportApi.Services.Ai;
using Xunit;

namespace TechSupportApi.Tests;

public class AiTests
{
    [Fact]
    public void ChunkerOverlapsAndRespectsMaximumLength()
    {
        var text = string.Join("\n\n", Enumerable.Range(1, 30).Select(i => $"Paragraph {i}: " + new string('x', 80)));

        var chunks = TextChunker.Split(text, maxChars: 300, overlap: 50);

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, c => Assert.InRange(c.Length, 1, 300));
        Assert.Contains("Paragraph 30", chunks[^1]);
        // Overlap: each chunk starts with text that the previous chunk ended with.
        for (var i = 1; i < chunks.Count; i++)
        {
            Assert.Contains(chunks[i][..20], chunks[i - 1]);
        }
    }

    [Fact]
    public void ChunkerReturnsNothingForBlankTextAndOneChunkForShortText()
    {
        Assert.Empty(TextChunker.Split(" \r\n "));
        Assert.Equal(["Reset the shuttle."], TextChunker.Split("Reset the shuttle.\r\n"));
    }

    [Fact]
    public void EmbeddingsArePaddedToColumnSizeAndOversizedOnesRejected()
    {
        var padded = KnowledgeService.ToVector(new float[] { 1, 2, 3 }).ToArray();

        Assert.Equal(AiOptions.EmbeddingDimensions, padded.Length);
        Assert.Equal(new float[] { 1, 2, 3, 0 }, padded[..4]);
        Assert.Throws<InvalidOperationException>(
            () => KnowledgeService.ToVector(new float[AiOptions.EmbeddingDimensions + 1]));
    }

    [Fact]
    public void ShuttleCodesAreFoundCaseInsensitivelyDeduplicatedAndLimited()
    {
        var codes = ChatPrompt.ExtractShuttleCodes(
            ["Why is shuttle-006 in error? Same for SHUTTLE-006 and Shuttle-12", "SHUTTLE-1 SHUTTLE-2"], max: 3);

        Assert.Equal(["SHUTTLE-006", "SHUTTLE-12", "SHUTTLE-1"], codes);
        Assert.Empty(ChatPrompt.ExtractShuttleCodes(["no codes here", "SHUTTLES-1"]));
    }

    [Fact]
    public void ContextContainsLiveDataAndKnowledgeSources()
    {
        var updated = new DateTime(2026, 11, 29, 10, 0, 0);
        var shuttle = new ShuttleMasterDto(1, "SHUTTLE-006", "v1.2.4", 93, null, 3791, true, null);
        var reading = new ShuttleTelemetryDto(
            5, 1, 1, 24.1m, "Running", "Critical", 46, null, null, 0m, null, null, "Closed", false, updated,
            "Online", 50, null, null, null, "Error", "E215", null);
        var fleet = new[]
        {
            new CurrentShuttleStatusDto("SHUTTLE-006", "A-01", 24.1m, "Running", "Critical", 46, 0m, null, "Error", "Online", updated)
        };
        var context = ChatPrompt.BuildContext(
            fleet,
            [new ShuttleAlarmDto(shuttle, reading)],
            [new ShuttleFocus(shuttle, [reading], [])],
            [new KnowledgeSearchResultDto(7, "Comms manual", "Restart the radio module.", 0.2)]);

        Assert.Contains("SHUTTLE-006: status=Error, location=A-01", context);
        Assert.Contains("errorCode=E215", context);
        Assert.Contains("Details for SHUTTLE-006", context);
        Assert.Contains("[Comms manual]\nRestart the radio module.", context);
        Assert.Contains("Unresolved events:\n- none", context.Replace("\r\n", "\n"));
    }
}
