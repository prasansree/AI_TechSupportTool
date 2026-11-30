using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TechSupportApi.DTOs;

namespace TechSupportApi.Services.Ai;

/// <summary>Builds the grounding context and instructions sent to the chat model.</summary>
public static partial class ChatPrompt
{
    public const string Instructions =
        """
        You are a technical support assistant for a warehouse shuttle system.
        Answer using only the CONTEXT below: live shuttle data and knowledge base excerpts.
        When you use a knowledge base excerpt, name the document it came from.
        If the context does not contain the answer, say so and suggest what to check next; never invent
        shuttle data, error codes or procedures. Keep answers short and practical.
        """;

    [GeneratedRegex(@"\bSHUTTLE-\d+\b", RegexOptions.IgnoreCase)]
    private static partial Regex ShuttleCodePattern();

    public static IReadOnlyList<string> ExtractShuttleCodes(IEnumerable<string> messages, int max = 3) =>
        messages.SelectMany(m => ShuttleCodePattern().Matches(m).Select(x => x.Value.ToUpperInvariant()))
            .Distinct().Take(max).ToArray();

    public static string BuildContext(
        IReadOnlyList<CurrentShuttleStatusDto> fleet,
        IReadOnlyList<ShuttleAlarmDto> alarms,
        IReadOnlyList<ShuttleFocus> focused,
        IReadOnlyList<KnowledgeSearchResultDto> knowledge)
    {
        var text = new StringBuilder("CONTEXT\n\nFleet status (latest reading per shuttle):\n");
        if (fleet.Count == 0)
        {
            text.AppendLine("- no shuttle data");
        }
        foreach (var s in fleet)
        {
            text.AppendLine(CultureInfo.InvariantCulture,
                $"- {s.ShuttleCode}: status={Show(s.ShuttleStatus)}, location={s.LocationCode}, " +
                $"alarm={Show(s.AlarmStatus)}, battery={Show(s.BatteryLevel)}%, temp={Show(s.TemperatureC)}C, " +
                $"motor={Show(s.MotorStatus)}, comms={Show(s.CommunicationStatus)}, " +
                $"updated={s.LastPositionUpdate:u}");
        }

        text.AppendLine("\nShuttles with an active alarm:");
        if (alarms.Count == 0)
        {
            text.AppendLine("- none");
        }
        foreach (var a in alarms)
        {
            text.AppendLine(CultureInfo.InvariantCulture,
                $"- {a.Shuttle.ShuttleCode}: alarm={Show(a.Telemetry.AlarmStatus)}, " +
                $"errorCode={Show(a.Telemetry.ErrorCode)}, at {a.Telemetry.LastPositionUpdate:u}");
        }

        foreach (var shuttle in focused)
        {
            text.AppendLine(CultureInfo.InvariantCulture,
                $"\nDetails for {shuttle.Shuttle.ShuttleCode} (health {Show(shuttle.Shuttle.BatteryHealth)}%, " +
                $"{Show(shuttle.Shuttle.TotalOperationalHours)} operating hours, firmware " +
                $"{Show(shuttle.Shuttle.FirmwareVersion)}, last maintenance {Show(shuttle.Shuttle.LastMaintenanceDate)}):");
            text.AppendLine("Recent telemetry, newest first:");
            foreach (var t in shuttle.Telemetry)
            {
                text.AppendLine(CultureInfo.InvariantCulture,
                    $"- {t.LastPositionUpdate:u}: status={Show(t.ShuttleStatus)}, alarm={Show(t.AlarmStatus)}, " +
                    $"error={Show(t.ErrorCode)}, temp={Show(t.TemperatureC)}C, motorTemp={Show(t.MotorTemperatureC)}C, " +
                    $"battery={Show(t.BatteryLevel)}%, speed={Show(t.ShuttleSpeed)}, door={Show(t.DoorStatus)}, " +
                    $"comms={Show(t.CommunicationStatus)} ({Show(t.CommunicationSignalStrength)})");
            }
            text.AppendLine("Unresolved events:");
            foreach (var e in shuttle.OpenEvents)
            {
                text.AppendLine(CultureInfo.InvariantCulture,
                    $"- {e.EventTimestamp:u}: {Show(e.ErrorCode)} {Show(e.EventDescription)}");
            }
            if (shuttle.OpenEvents.Count == 0)
            {
                text.AppendLine("- none");
            }
        }

        text.AppendLine("\nKnowledge base excerpts:");
        if (knowledge.Count == 0)
        {
            text.AppendLine("- none relevant");
        }
        foreach (var k in knowledge)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"[{k.DocumentName}]\n{k.ChunkText}\n");
        }
        return text.ToString();
    }

    private static string Show<T>(T? value) =>
        value is null ? "n/a" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "n/a";
}

public sealed record ShuttleFocus(
    ShuttleMasterDto Shuttle, IReadOnlyList<ShuttleTelemetryDto> Telemetry, IReadOnlyList<ShuttleEventDto> OpenEvents);
