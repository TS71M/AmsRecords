using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.Assistant;

public static class AssistantReadingReview
{
    const string IntendedReading = @"(?:(?:sorry|entschuldigung|actually|no|nein)[,.]?\s+)?(?:i\s+meant|ich\s+meinte|make\s+that|mach\s+daraus|it\s+should\s+be|es\s+sollte\s+heißen),?"
        + @"|(?:no|sorry)[,.]?\s+it\s+was|(?:nein|entschuldigung)[,.]?\s+es\s+waren?|(?:correction|korrektur)\s*[:,]";
    const string WithoutAttachment = @"(?![^\r\n]*\b(?:photo|image|attachment|pdf|report|foto|bild|anhang|bericht)\b)";
    public const string InstructionPattern = WithoutAttachment + @"\s*(?:(?:please|bitte)\s+)?(?:(?:change|correct|set|update)\s+(?:this|the current)\s+(?:reading|measurement)\s+(?:from\s+(?<previous>[^\r\n]+?)\s+)?to|actually,?\s+it\s+was|(?:ändere|korrigiere)\s+(?:diesen|den aktuellen)\s+messwert\s+(?:von\s+(?<vorher>[^\r\n]+?)\s+)?auf|es\s+waren?\s+doch|"
        + IntendedReading + @")\s+(?<reading>[^\r\n]+?)\s*";
    const string HoleNumber = @"(?:[0-9]{1,3}|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    const string SurfaceName = """(?:"[^"\r\n]{1,100}"|[„“][^“”\r\n]{1,100}[“”]|[^"„“”\r\n;!?]{1,100}?)""";
    const string NamedTarget = @"(?:(?:on\s+green|auf\s+grün)\s+(?<trailingHole>" + HoleNumber + @")"
        + @"|(?:on\s+(?:the\s+)?surface|auf\s+(?:der\s+)?(?:teil)?fläche)\s+(?<surface>" + SurfaceName + "))";
    public const string NamedGreenSpeedInstructionPattern = @"^\s*" + WithoutAttachment
        + @"(?:(?:(?:actually,?\s+(?:(?:the\s+)?green[ -]speed\s+on\s+)?|(?:please\s+)?(?:change|correct|set|update)\s+(?:the\s+)?green[ -]speed\s+(?:on|for)\s+)green\s+"
        + @"|(?:auf\s+|(?:bitte\s+)?(?:korrigiere|ändere)\s+die\s+(?:grüngeschwindigkeit|grünschnelligkeit)\s+auf\s+|(?:tatsächlich,?\s+)?die\s+grünschnelligkeit\s+auf\s+)grün\s+)"
        + "(?<hole>" + HoleNumber + @")\s+(?:was|to|waren?\s+es\s+doch|war(?:\s+doch)?|betrug|auf)\s+(?<reading>[^\r\n]+?)"
        + "|(?:" + IntendedReading + @")\s+(?<leadingReading>[^\r\n;!?]{1,100}?)\s+" + NamedTarget + @"[.!]?)\s*$";
    static readonly Regex Instruction = new(
        @"\A" + InstructionPattern + @"\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public static string? ReadInstruction(string question) => ReadChange(question)?.Reading;

    public static (string? Previous, string Reading)? ReadChange(string question)
    {
        if (question.Length > 250 || Instruction.Match(question) is not { Success: true } match) return null;
        var previous = match.Groups["previous"].Success ? match.Groups["previous"] : match.Groups["vorher"];
        var reading = match.Groups["reading"].Value;
        return previous.Success ? (previous.Value, reading) : ReadContrast(reading);
    }

    static (string? Previous, string Reading) ReadContrast(string instruction)
    {
        var separator = Regex.Match(instruction, @"(?:\s*[,;]\s*|\s+)(?:not|instead\s+of|nicht|statt|anstatt)\s+",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
        return separator.Success
            ? (instruction[(separator.Index + separator.Length)..], instruction[..separator.Index])
            : (null, instruction);
    }

    public static (int? Hole, string? Surface, string Reading, string? Previous)? ReadNamedGreenSpeedInstruction(string question)
    {
        if (question.Length > 250) return null;
        var match = Regex.Match(question, NamedGreenSpeedInstructionPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));
        if (!match.Success) return null;
        var targetFirst = match.Groups["hole"].Success;
        var change = ReadContrast(match.Groups[targetFirst ? "reading" : "leadingReading"].Value);
        if (match.Groups["surface"] is { Success: true } surface)
        {
            var name = surface.Value.Trim().Trim('"', '„', '“', '”').Trim();
            return name.Length > 0 ? (null, name, change.Reading, change.Previous) : null;
        }
        var text = match.Groups[targetFirst ? "hole" : "trailingHole"].Value;
        var hole = int.TryParse(text, out var number) ? number : AssistantSpokenNumbers.ReadCardinalPhrase(text);
        return hole is > 0 and <= 999 ? (hole.Value, null, change.Reading, change.Previous) : null;
    }
}
