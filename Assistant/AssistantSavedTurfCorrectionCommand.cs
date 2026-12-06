using System.Text.RegularExpressions;
using AmsRecords.Ibus;

namespace AmsRecords.Assistant;

public static class AssistantSavedTurfCorrectionCommand
{
    public const int MaximumLength = 450;
    public const string Pattern =
        @"^[ \t]*(?:(?:please[ \t]+)?(?:correct|change)[ \t]+(?:the[ \t]+)?saved[ \t]+(?:(?<cut>cutting[ -]height)|(?<clip>clipping[ \t]+volume))[ \t]+(?:on|for)"
        + @"|(?:bitte[ \t]+)?korrigiere[ \t]+(?:die[ \t]+gespeicherte[ \t]+(?<schnitt>schnitthöhe)|das[ \t]+gespeicherte[ \t]+(?<gut>schnittgutvolumen))[ \t]+(?:auf|für))"
        + @"[ \t]+(?<location>[^;?!\r\n]{1,140}?)(?<dayInsert>)(?:[ \t]+(?:from|on|vom|am)[ \t]+(?<day>\d{4}-\d{2}-\d{2}|\d{1,2}\.\d{1,2}\.\d{4}|[\p{L}\d][\p{L}\d .,\-]{3,62}?))?"
        + @"(?<clockInsert>)(?:[ \t]+(?:at|um)[ \t]+(?<clock>[^;?!\r\n]{1,55}?))?[ \t]+(?:to|auf)[ \t]+(?<reading>[^;?!\r\n]{1,90}?)[ \t]*[.!]?[ \t]*$";

    static readonly Regex Instruction = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static Match? Match(string question)
        => question.Length <= MaximumLength && Instruction.Match(question) is { Success: true } match ? match : null;

    public static string Module(Match match)
        => match.Groups["cut"].Success || match.Groups["schnitt"].Success ? ModuleAccessCatalog.CuttingHeight : ModuleAccessCatalog.ClippingVolume;

    public static AssistantTurfCorrectionDateReviewDto? AskForDate(string question, string? culture)
        => Match(question) is { } match ? AssistantTurfCorrectionDateReviewDto.ForInstruction(question, culture, Module(match), match,
            match.Groups["gut"].Success || match.Groups["schnitt"].Success ? " vom " : " from ", MaximumLength) : null;

    public static AssistantTurfCorrectionTimeReviewDto? AskForTime(string question, IReadOnlyList<string> times)
        => Match(question) is { } match ? AssistantTurfCorrectionTimeReviewDto.ForInstruction(question, match,
            match.Groups["gut"].Success ? " um " : " at ", times, MaximumLength) : null;
}
