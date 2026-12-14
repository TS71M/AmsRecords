using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.Assistant;

public static class AssistantSavedGreenMoistureCommand
{
    const string Day = @"(?:\d{4}-\d{2}-\d{2}|\d{1,2}\.\d{1,2}\.\d{4}|today|yesterday|heute|gestern)";
    const string Hole = @"[1-9][0-9]{0,2}|" + AssistantSpokenNumbers.CardinalPhrasePattern;
    public const string Pattern =
        """^\s*(?:(?:please|bitte)[ ,]+)?(?:(?:what is|what was|what's|show me)\s+(?:the\s+)?(?:latest\s+|last\s+)?(?:saved\s+)?(?:tdr\s+)?(?:soil\s+)?moisture(?:\s+reading)?\s+on\s+green|(?:(?<trend>how did (?:tdr\s+)?(?:soil\s+)?moisture change)|(?<comparison>compare (?:the\s+)?(?:saved\s+)?(?:tdr\s+)?(?:soil\s+)?moisture))\s+on\s+green|(?:wie hoch ist|wie hoch war|zeige mir)\s+(?:die\s+)?(?:letzte\s+|neueste\s+)?(?:gespeicherte\s+)?(?:tdr[- ]?)?bodenfeuchte\s+auf\s+grün|(?:(?<trend_de>wie hat sich die bodenfeuchte verändert)|(?<comparison_de>vergleiche (?:die\s+)?(?:gespeicherte\s+)?bodenfeuchte))\s+auf\s+grün|(?<which>which (?:was|is) (?:drier|wetter)[ ,:]+green|welches grün (?:war|ist) (?:trockener|nasser)[ ,:]+grün))\s+(?<hole>"""
        + Hole
        + @")(?:\s+(?:and|und|or|oder|versus|vs\.?|compared (?:to|with))\s+(?:green|grün)\s+(?<otherHole>" + Hole + @"))?"
        + @"(?:\s+(?:(?:on|am|between|zwischen|from|vom)\s+)?(?<firstDay>" + Day
        + @")(?:\s+(?:and|und|to|bis)\s+(?:(?:on|am|zum)\s+)?(?<secondDay>" + Day + @"))?)?"
        + """(?:\s+(?:at|bei|in)\s+["“„](?<course>[^"“”\r\n]{1,160})["“”])?\s*[.!?]?\s*$""";

    static readonly Regex Instruction = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    public const string CourseReplyPattern = @"^\s*(?:moisture\s+course|bodenfeuchte[ -]anlage)(?:\s*:\s*|\s+)";
    static readonly Regex CourseReply = new(CourseReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public readonly record struct Lookup(int Hole, bool Compare, string? Course, string? FirstDay, string? SecondDay, int? OtherHole);

    public static bool IsCourseReply(string question) => question.Length <= 200 && CourseReply.IsMatch(question);

    public static (string? Course, bool Explicit)? ReadCourseReply(string question)
        => IsCourseReply(question)
            ? AssistantSavedTurfLookupCommand.ReadShortCourseAnswer(question[CourseReply.Match(question).Length..])
            : null;

    public static Lookup? Read(string question)
    {
        if (question.Length > 300 || Instruction.Match(question) is not { Success: true } match) return null;
        var hole = ReadHole(match.Groups["hole"].Value);
        var firstDay = Value("firstDay");
        var secondDay = Value("secondDay");
        var which = match.Groups["which"].Success;
        var comparison = which || match.Groups["comparison"].Success || match.Groups["comparison_de"].Success;
        var compare = comparison || secondDay is not null || match.Groups["trend"].Success || match.Groups["trend_de"].Success;
        var other = Value("otherHole");
        var otherHole = other is null ? null : ReadHole(other);
        return hole is > 0 and <= 999 && (other is null ? !which : comparison && otherHole is > 0 and <= 999)
            ? new(hole.Value, compare, Value("course")?.Trim(), firstDay, secondDay, otherHole) : null;

        string? Value(string group) => match.Groups[group].Success ? match.Groups[group].Value : null;
    }

    static int? ReadHole(string literal) => int.TryParse(literal, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
        ? number : AssistantSpokenNumbers.ReadCardinalPhrase(literal);
}
