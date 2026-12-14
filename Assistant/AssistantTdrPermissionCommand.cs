using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantTdrPermissionCommand
{
    const string Course = """(?:"[^"\r\n?!;]{1,100}"|“[^”\r\n?!;]{1,100}”|„[^”\r\n?!;]{1,100}”|[\p{L}\p{N}][^"“”„\r\n?!;]{0,99}?)""";
    public const string Pattern = @"^\s*(?:(?:can i|why (?:can['’]t i|can i not)) (?:record|enter|save) (?:tdr|t[. ]+d[. ]+r\.?)\s+(?:measurements|readings)(?: here)?"
        + @"|(?:kann|darf) ich (?:hier )?tdr[ -]messungen (?:erfassen|eingeben|speichern)"
        + @"|warum (?:kann|darf) ich (?:hier )?keine tdr[ -]messungen (?:erfassen|eingeben|speichern))"
        + @"(?: (?:on (?:the )?course|at (?:the )?course|auf der anlage|auf dem platz) (?<course>" + Course + @"))?\s*[.!?]?\s*$";
    static readonly Regex Instruction = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool TryRead(string question, out string? course)
    {
        course = null;
        if (question.Length > 250 || question.IndexOfAny(['\r', '\n']) >= 0) return false;
        var match = Instruction.Match(question);
        if (!match.Success) return false;
        var literal = match.Groups["course"].Value.Trim().Trim('"', '“', '”', '„').Trim();
        if (literal.Length > 0) course = literal;
        return true;
    }
}
