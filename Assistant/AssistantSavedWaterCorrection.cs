using System.Globalization;
using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public sealed record AssistantSavedWaterCorrection(string Title, DateOnly? Day, string Number, AssistantLabImportReadingCommand Reading)
{
    const string NumberPattern = """[\p{L}\p{N}][\p{L}\p{N} ./_()-]{0,59}""";
    public const string Pattern = """(?:(?:please|bitte)\s+)?(?<verb>correct|fix|korrigiere)\s+(?:(?:the|den|die|das)\s+)?(?<analyte>[^?;\r\n]{1,100}?)\s+(?:in|of|im)\s+(?:(?:the|dem)\s+)?(?<latest>(?:latest|most recent|(?:neueste|letzte)[nm]?)\s+)?(?:water\s+report|wasserbericht)(?:\s+(?:for|titled|named|für|namens)\s+(?<title>[^?;\r\n]{1,100}?))?(?<dateInsert>)(?:\s+(?:issued\s+on|ausgestellt\s+am)\s+(?<date>\d{4}-\d{2}-\d{2})(?<numberInsert>)(?:\s+(?:report\s+number|berichtsnummer)\s+"(?<number>"""
        + NumberPattern + """)")?)?\s+(?:to|auf)\s+(?<reading>[^?;\r\n]+)""";
    static readonly Regex Instruction = new(@"\A" + Pattern + @"\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static AssistantSavedWaterCorrection? Read(string question)
    {
        if (question.Length > 350 || Instruction.Match(question.Trim()) is not { Success: true } match)
            return null;
        var latest = match.Groups["latest"].Success;
        var date = match.Groups["date"];
        if (latest == date.Success) return null;
        DateOnly? day = null;
        if (date.Success)
        {
            if (!DateOnly.TryParseExact(date.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                || parsed == DateOnly.MinValue) return null;
            day = parsed;
        }
        var title = match.Groups["title"].Value.Trim().Trim('"', '“', '”', '„').Trim();
        var analyte = match.Groups["analyte"].Value.Trim();
        var reading = match.Groups["reading"].Value.Trim().TrimEnd('.', '!').TrimEnd();
        var number = match.Groups["number"].Value.Trim();
        return analyte.Length > 0 && reading.Length > 0 ? new(title, day, number, new(analyte, reading)) : null;
    }

    public bool Matches(string title, DateTime issueDate, string? reportNumber)
        => (Title.Length == 0 || string.Equals(Title, title.Trim(), StringComparison.OrdinalIgnoreCase))
            && (Day is null || Day == DateOnly.FromDateTime(issueDate))
            && (Number.Length == 0 || string.Equals(Number, reportNumber?.Trim(), StringComparison.OrdinalIgnoreCase));

    public static bool IsSelectableNumber(string number) => Regex.IsMatch(number, @"\A" + NumberPattern + @"\z", RegexOptions.CultureInvariant);

    public static AssistantWaterReportNumberReviewDto AskForNumber(string question, IReadOnlyList<AssistantFormChoiceDto> choices)
    {
        var text = question.Trim();
        var match = Instruction.Match(text);
        var insert = match.Groups["numberInsert"].Index;
        var separator = match.Groups["verb"].Value.Equals("korrigiere", StringComparison.OrdinalIgnoreCase)
            ? " berichtsnummer \"" : " report number \"";
        return new(text[..insert] + separator, "\"" + text[insert..], choices);
    }

    public static string PinIssueDate(string question, DateOnly day)
    {
        var text = question.Trim();
        var match = Instruction.Match(text);
        var latest = match.Groups["latest"];
        var insert = match.Groups["dateInsert"].Index;
        var separator = match.Groups["verb"].Value.Equals("korrigiere", StringComparison.OrdinalIgnoreCase)
            ? " ausgestellt am " : " issued on ";
        return text[..latest.Index] + text[(latest.Index + latest.Length)..insert]
            + separator + day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + text[insert..];
    }
}
