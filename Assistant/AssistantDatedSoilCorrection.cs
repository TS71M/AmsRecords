using System.Globalization;
using System.Text.RegularExpressions;
using Lib.Models;

namespace AmsRecords.Assistant;

public sealed record AssistantDatedSoilCorrection(string Sample, string Date, AssistantLabImportReadingCommand Reading, bool Latest)
{
    public const string Pattern = @"(?:(?:please|bitte)\s+)?(?<verb>correct|change|korrigiere|ändere)\s+(?<analyte>[^\r\n]+?)\s+(?:in|im)\s+(?:(?:the|der)\s+)?(?<latest>(?:latest|most recent|(?:neueste|letzte)[nr]?)\s+)?(?<sample>[^\r\n]+?)\s+(?:(?:soil\s+)?sample|bodenprobe|probe)(?<dateInsert>)(?:\s+(?:from|dated|vom)\s+(?<date>[^\r\n]+?))?\s+(?:to|auf)\s+(?<reading>[^\r\n]+)";
    static readonly Regex Instruction = new(@"\A" + Pattern + @"\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static AssistantDatedSoilCorrection? Read(string question)
    {
        if (question.Length > 350 || question.Contains('?')
            || Instruction.Match(question.Trim()) is not { Success: true } match) return null;
        var source = match.Groups["sample"].Value.Trim().Trim('"', '“', '”', '„').Trim();
        var analyte = match.Groups["analyte"].Value.Trim();
        var reading = match.Groups["reading"].Value.TrimEnd('.', '!').TrimEnd();
        return source.Length == 0 || analyte.Length == 0 || reading.Length == 0
            ? null : new(source, match.Groups["date"].Value.Trim(), new(analyte, reading), match.Groups["latest"].Success);
    }

    public bool MatchesSample(string surface, string? method)
    {
        var name = surface.Trim();
        if (string.Equals(Sample, name, StringComparison.OrdinalIgnoreCase)) return true;
        if (string.IsNullOrWhiteSpace(method)) return false;
        var code = method.Trim();
        return string.Equals(Sample, $"{name} {code}", StringComparison.OrdinalIgnoreCase)
            || SoilExtractMethods.All.Any(item => string.Equals(item.Code, code, StringComparison.OrdinalIgnoreCase)
                && string.Equals(Sample, $"{name} {item.Name}", StringComparison.OrdinalIgnoreCase));
    }

    public static AssistantSoilCorrectionReviewDto AskForDate(string question, string? culture)
    {
        var text = question.Trim();
        var match = Instruction.Match(text);
        var date = match.Groups["date"];
        if (date.Success)
        {
            var dayMonth = AssistantCalendarDates.ReadDayAndMonth(date.Value, culture);
            return new(dayMonth is null ? "date" : "year", text[..date.Index], text[(date.Index + date.Length)..])
                { DayMonth = dayMonth };
        }
        var insert = match.Groups["dateInsert"].Index;
        return new("date", text[..insert] + DateSeparator(match), text[insert..]);
    }

    public static string PinLatestDate(string question, DateOnly day)
    {
        var text = question.Trim();
        var match = Instruction.Match(text);
        var latest = match.Groups["latest"];
        var insert = match.Groups["dateInsert"].Index;
        return text[..latest.Index] + text[(latest.Index + latest.Length)..insert]
            + DateSeparator(match) + day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + text[insert..];
    }

    static string DateSeparator(Match match)
        => match.Groups["verb"].Value.ToLowerInvariant() is "korrigiere" or "ändere" ? " vom " : " from ";

    public AssistantSoilCorrectionReviewDto AskForMethod(string question, IReadOnlyList<AssistantFormChoiceDto> choices)
    {
        var text = question.Trim();
        var sample = Instruction.Match(text).Groups["sample"];
        return new("method", text[..sample.Index] + Sample + " ", text[(sample.Index + sample.Length)..], choices);
    }
}
