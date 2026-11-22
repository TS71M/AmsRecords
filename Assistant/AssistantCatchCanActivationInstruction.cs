using System.Globalization;
using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public sealed record AssistantCatchCanActivationInstruction(bool Active, DateOnly DayUtc, TimeOnly? MinuteUtc)
{
    public const string Pattern = """^\s*(?:(?:please|bitte)\s+)?(?<action>deactivate|reactivate|deaktiviere|reaktiviere)\s+(?:the\s+|den\s+)?catch[- ]can[- ]test\s+(?:on|from|vom)\s+(?<day>[0-9]{4}-[0-9]{2}-[0-9]{2})(?:[ T](?<minute>[0-9]{2}:[0-9]{2})\s+UTC)?\s*[.!]?\s*$""";

    public static AssistantCatchCanActivationInstruction? Parse(string question)
    {
        var match = Regex.Match(question, Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success || !DateOnly.TryParseExact(match.Groups["day"].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var day) || day == DateOnly.MaxValue) return null;
        TimeOnly? minute = null;
        if (match.Groups["minute"].Success)
        {
            if (!TimeOnly.TryParseExact(match.Groups["minute"].Value, "HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed)) return null;
            minute = parsed;
        }
        var active = match.Groups["action"].Value.StartsWith("re", StringComparison.OrdinalIgnoreCase);
        return new(active, day, minute);
    }
}
