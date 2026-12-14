using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.Assistant;

public static class AssistantLeafNitrateLookupCommand
{
    const string Name = """(?:"[^"\r\n?!;]{1,100}"|“[^”\r\n?!;]{1,100}”|„[^“”\r\n?!;]{1,100}[“”]|[\p{L}\p{N}][\p{L}\p{M}\p{N} '&-]{0,99}?)""";
    const string Hole = @"(?:[1-9][0-9]{0,2}|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    const string Pattern = @"^[ \t]*(?:(?:(?:what[ \t]+(?:is|was)|show(?:[ \t]+me)?)[ \t]+(?:the[ \t]+)?(?:latest|last)[ \t]+saved[ \t]+leaf[ -]nitrate(?:[ \t]+reading)?[ \t]+(?:on|for)"
        + @"|(?:wie[ \t]+lautet|zeige(?:[ \t]+mir)?)[ \t]+(?:der|den)[ \t]+(?:letzte|neueste)n?[ \t]+gespeicherten?[ \t]+blattnitratwert[ \t]+(?:auf|für))[ \t]+"
        + @"(?:(?<green>green|grün)[ \t]+|(?:area|fläche)[ \t]+(?<area>" + Name
        + @")[ \t]+(?:on[ \t]+hole|auf[ \t]+loch)[ \t]+)(?<hole>" + Hole + @"))"
        + @"(?:[ \t]+(?:and[ \t]+what[ \t]+should[ \t]+I[ \t]+check[ \t]+next|und[ \t]+was[ \t]+soll[ \t]+ich[ \t]+als[ \t]+Nächstes[ \t]+prüfen))?[ \t]*[.!?]?[ \t]*$";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Exact = new(Pattern, Options, TimeSpan.FromMilliseconds(100));
    public static readonly string TextOnlyPattern = Regex.Replace(Pattern, @"\(\?<\w+>", "(?:");

    public static (string Area, int Hole)? Read(string question)
    {
        if (question.Length > 240 || question.IndexOfAny(['\n', '\r']) >= 0) return null;
        var match = Exact.Match(question);
        if (!match.Success) return null;
        var area = (match.Groups["area"].Success ? match.Groups["area"] : match.Groups["green"]).Value.Trim().Trim('"', '“', '”', '„').Trim();
        var holeText = match.Groups["hole"].Value;
        var hole = int.TryParse(holeText, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number : AssistantSpokenNumbers.ReadCardinalPhrase(holeText);
        return hole is >= 1 and <= 999 && area.Length > 0 ? (area, hole.Value) : null;
    }
}
