using System.Globalization;
using System.Text.RegularExpressions;
using static AmsRecords.ApplicationPlanner.ApplicationPlannerDtos;

namespace AmsRecords.Assistant;

public sealed record AssistantScheduleCommand(string Action, string Product, string? Zone, DateOnly CurrentDate,
    DateOnly? NewDate, string? Note, bool Weather)
{
    static readonly Regex Instruction = new(
        """^(?:(?:please|bitte) +)?(?<verb>postpone|skip|reopen|verschiebe|überspringe|reaktiviere) (?:bitte )?(?:(?:the )?(?:skipped )?application of |die (?:ausgelassene )?anwendung von )?"""
        + """(?<product>(?<quoted>["“„][^"“”„]{1,150}["“”])|[^"“”„;!?]{1,150}?)(?: (?:in (?:the )?zone|in der zone) ["“„](?<zone>[^"“”„]{1,100})["“”])?(?<dateStart>)"""
        + $$"""(?: (?:from|on|vom|am) (?:the )?(?<current>{{AssistantCalendarDates.DateLiteralPattern}}))?(?: (?:to|auf) (?:the |den )?(?<next>{{AssistantCalendarDates.DateLiteralPattern}}))?"""
        + """(?: (?<weather>because of weather|wegen des wetters))?(?: (?:with note|mit notiz) ["“„](?<note>[^"“”„]{1,1000})["“”])?[.!]?$""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    static readonly Regex DateClauseInProduct = new(
        $@"\s+(?:from|on|vom|am)\s+(?:the\s+)?(?:[0-9]|(?:today|tomorrow|yesterday|heute|morgen|gestern|{AssistantCalendarDates.MonthNames})\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    public string Reason => Weather || IsWeather(Note) ? "Weather" : "Other";

    public static bool TryRead(string question, out AssistantScheduleCommand? command)
        => TryRead(question, out command, out _);

    public static bool TryRead(string question, out AssistantScheduleCommand? command, out string? missingDate)
    {
        command = null;
        missingDate = null;
        if (Match(question) is not { } match) return false;
        var action = match.Groups["verb"].Value.ToLowerInvariant() switch
        {
            "postpone" or "verschiebe" => "Postpone",
            "skip" or "überspringe" => "Skip",
            _ => "Reopen"
        };
        if (action == "Skip" && match.Groups["next"].Success) return true;
        if (!match.Groups["current"].Success)
        {
            if (!match.Groups["quoted"].Success)
            {
                if (!match.Groups["next"].Success) return false;
                if (DateClauseInProduct.IsMatch(match.Groups["product"].Value)) return true;
            }
            missingDate = "current";
            return true;
        }
        var currentText = match.Groups["current"].Value;
        if (!TryDate(currentText, out var current))
        {
            if (AssistantCalendarDates.IsDateWithoutYear(currentText)) missingDate = "current";
            return true;
        }
        DateOnly? next = null;
        if (match.Groups["next"] is { Success: true } destination)
        {
            if (!TryDate(destination.Value, out var date))
            {
                if (AssistantCalendarDates.IsDateWithoutYear(destination.Value)) missingDate = "destination";
                return true;
            }
            next = date;
        }
        if (action == "Postpone" && !next.HasValue)
        {
            missingDate = "destination";
            return true;
        }
        if (action == "Postpone" && next <= current) return true;
        var weather = match.Groups["weather"];
        var note = match.Groups["note"].Value.Trim();
        command = new(action, Clean(match.Groups["product"].Value), match.Groups["zone"] is { Success: true } zone ? Clean(zone.Value) : null,
            current, action == "Reopen" ? next ?? current : next,
            note.Length > 0 ? note : weather.Success ? weather.Value : null, weather.Success);
        return true;
    }

    public static string? CompleteDate(string instruction, string answer)
    {
        if (answer.Length is < 1 or > 100 || !TryRead(instruction, out _, out var missingDate)
            || missingDate is null || Match(instruction) is not { } match) return null;
        var literal = Regex.Replace(answer.Trim(), @"^(?:date|year|datum|jahr|fecha|data)(?:\s*:\s*|\s+)", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            .TrimEnd('.', '!').TrimEnd();
        var group = match.Groups[missingDate == "current" ? "current" : "next"];
        DateOnly date;
        if (group.Success)
        {
            // An explicit full date may complete the named day but cannot silently switch it.
            if (TryDate(literal, out var fullDate))
            {
                if (!TryDate(FormattableString.Invariant($"{group.Value} {fullDate.Year:0000}"), out date) || date != fullDate)
                    return null;
            }
            else if (!TryDate(group.Value + " " + literal, out date)) return null;
        }
        else if (!TryDate(literal, out date)) return null;
        var normalized = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (group.Success) return string.Concat(instruction.AsSpan(0, group.Index), normalized, instruction.AsSpan(group.Index + group.Length));
        if (missingDate == "current") return instruction.Insert(match.Groups["dateStart"].Index, " from " + normalized);
        return instruction.Insert(match.Groups["current"].Index + match.Groups["current"].Length, " to " + normalized);
    }

    static Match? Match(string question)
    {
        if (question.Length > 1360 || question.Contains('\r') || question.Contains('\n')) return null;
        var match = Instruction.Match(question);
        return match.Success ? match : null;
    }

    public IReadOnlyList<ApplicationPlanItemSummaryDto> Candidates(IEnumerable<ApplicationPlanItemSummaryDto> items)
        => items.Where(item => !item.IsDone && !string.IsNullOrWhiteSpace(item.ScheduleEditToken)
            && ((item.ScheduleStatus == "Skipped") == (Action == "Reopen"))
            && ScheduledDate(item) == CurrentDate && SameName(item.ProductName, Product)).ToArray();

    public static DateOnly ScheduledDate(ApplicationPlanItemSummaryDto item)
        => item.CurrentScheduledLocalDate ?? item.PlannedLocalDate ?? DateOnly.FromDateTime(item.PlannedDate);

    public static bool SameName(string? left, string? right)
        => left is not null && right is not null && string.Equals(Clean(left), Clean(right), StringComparison.OrdinalIgnoreCase);

    public static string Clean(string value) => value.Trim().Trim('"', '“', '”', '„').Trim();

    static bool TryDate(string value, out DateOnly date)
    {
        date = AssistantCalendarDates.ReadExactDate(value, CultureInfo.CurrentCulture.Name) ?? default;
        return date.Year is >= 1900 and <= 2100;
    }

    static bool IsWeather(string? note) => note?.TrimEnd('.', '!').ToLowerInvariant()
        is "weather" or "wetter" or "because of weather" or "wegen des wetters";
}
