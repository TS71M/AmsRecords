using System.Text.RegularExpressions;
using AmsRecords.Ibus;

namespace AmsRecords.Assistant;

public static class AssistantSavedGreenSpeedCorrectionCommand
{
    public const int MaximumLength = 450;
    const string NamedDay = @"\d{1,2}(?:st|nd|rd|th|\.)?";
    const string NamedDate = @"(?:\p{L}+\s+(?:the\s+)?" + NamedDay
        + "|" + NamedDay + @"\s+(?:of\s+)?\p{L}+)(?:\s*,\s*|\s+)\d{4}";
    const string SpokenDate = @"[\p{L}\d][\p{L}\d .,\-]{3,62}?";
    public const string Pattern =
        @"^\s*(?:(?:please\s+)?(?:correct|change)\s+(?:the\s+)?saved\s+green[ -]speed\s+(?:on|for)\s+"
        + @"|(?<german>(?:bitte\s+)?korrigiere\s+(?:die\s+)?gespeicherte\s+grün(?:schnelligkeit|geschwindigkeit)\s+(?:auf|für)\s+))"
        + @"(?<surface>[^;?!\r\n]{1,140}?)(?<dayInsert>)(?:\s+(?:from|on|vom|am)\s+(?<day>\d{4}-\d{2}-\d{2}|\d{1,2}\.\d{1,2}\.\d{4}|" + NamedDate + "|" + SpokenDate + "))?"
        + @"(?<clockInsert>)(?:\s+(?:at|um)\s+(?<clock>[^;?!\r\n]{1,55}?))?"
        + @"\s+(?:to|auf)\s+(?<reading>[^;?!\r\n]{1,90}?)\s*[.!]?\s*$";

    static readonly Regex Instruction = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static Match? Match(string question)
        => question.Length <= MaximumLength && Instruction.Match(question) is { Success: true } match ? match : null;

    public static AssistantTurfCorrectionDateReviewDto? AskForDate(string question, string? culture)
        => Match(question) is { } match ? AssistantTurfCorrectionDateReviewDto.ForInstruction(question, culture,
            ModuleAccessCatalog.GreenSpeed, match, match.Groups["german"].Success ? " vom " : " from ", MaximumLength) : null;

    public static AssistantTurfCorrectionTimeReviewDto? AskForTime(string question, IReadOnlyList<string> times)
        => Match(question) is { } match ? AssistantTurfCorrectionTimeReviewDto.ForInstruction(question, match,
            match.Groups["german"].Success ? " um " : " at ", times, MaximumLength) : null;
}
