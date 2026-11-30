using System.Text;

namespace TechSupportApi.Services.Ai;

public static class TextChunker
{
    /// <summary>
    /// Splits text into overlapping chunks of at most <paramref name="maxChars"/>, preferring to break
    /// at paragraph, line, sentence or word boundaries.
    /// </summary>
    public static IReadOnlyList<string> Split(string text, int maxChars = 1000, int overlap = 150)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxChars, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(overlap);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(overlap, maxChars);

        var normalized = Normalize(text);
        var chunks = new List<string>();
        var start = 0;
        while (start < normalized.Length)
        {
            var end = Math.Min(start + maxChars, normalized.Length);
            if (end < normalized.Length)
            {
                end = FindBreak(normalized, start, end);
            }
            var chunk = normalized[start..end].Trim();
            if (chunk.Length > 0)
            {
                chunks.Add(chunk);
            }
            if (end >= normalized.Length)
            {
                break;
            }
            start = Math.Max(end - overlap, start + 1);
        }
        return chunks;
    }

    private static string Normalize(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var line in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            builder.Append(line.TrimEnd()).Append('\n');
        }
        return builder.ToString().Trim();
    }

    // Only break in the last 30% of the window so chunks never become tiny.
    private static int FindBreak(string text, int start, int end)
    {
        var minimum = start + (end - start) * 7 / 10;
        foreach (var separator in new[] { "\n\n", "\n", ". ", " " })
        {
            var index = text.LastIndexOf(separator, end - 1, end - minimum, StringComparison.Ordinal);
            if (index >= minimum)
            {
                return index + separator.Length;
            }
        }
        return end;
    }
}
