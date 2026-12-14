using System.Text.RegularExpressions;

namespace AmsRecords.Weather;

public static class AssistantWeatherCoordinateCommand
{
    const string Target = @"[^\r\n!?]{1,100}?";
    const string QuotedName = @"\x22[^\x22\r\n!?]{1,100}\x22|[„“][^“”\r\n!?]{1,100}[“”]";
    const string MoveTarget = "(?:" + QuotedName + """|[^"„“”\r\n!?]{1,100})""";
    const string RenameTarget = "(?:" + QuotedName + """|[^"„“”\r\n!?]{1,100}?)""";
    const string LocationNameValue = QuotedName
        + """|(?:(?![ \t]+(?:at|for|on|with|if|and|bei|für|auf|mit|falls|und|hinzu)\b)[\p{L}\p{M}\p{N} .,&'’()/-]){1,100}?""";
    public const string LocationNamePattern = "(?<name>" + LocationNameValue + ")";
    const string EnglishSubject = @"(?:(?:the[ \t]+)?(?:additional[ \t]+)?weather[ \t]+location[ \t]+)?";
    const string GermanSubject = @"(?:(?:den[ \t]+)?(?:zusätzlichen[ \t]+)?wetterstandort[ \t]+)?";
    public const string LatitudeLabels = "latitude|lat|breitengrad";
    public const string LongitudeLabels = "longitude|lon|lng|längengrad";
    public const string CreatePattern = @"^[ \t]*(?:(?:please|bitte)[ \t]+)?(?:"
        + @"(?:add|create)[ \t]+(?:an?[ \t]+)?(?:additional[ \t]+)?weather[ \t]+location"
        + @"(?:[ \t]+(?:named|called)[ \t]+" + LocationNamePattern + ")?"
        + @"(?:[ \t]+at[ \t]+(?<coordinates>[^\r\n!?]{1,120}?))?"
        + @"|(?:erstelle|füge)[ \t]+(?:einen[ \t]+)?(?:zusätzlichen[ \t]+)?wetterstandort"
        + @"(?:[ \t]+namens[ \t]+(?<germanName>" + LocationNameValue + "))?"
        + @"(?:[ \t]+bei[ \t]+(?<germanCoordinates>[^\r\n!?]{1,120}?))?(?:[ \t]+hinzu)?"
        + @")[ \t]*[.!]?[ \t]*$";
    const string Coordinate = LatitudeLabels + "|" + LongitudeLabels;
    public const string Pattern = @"^[ \t]*(?:(?:please|bitte)[ \t]+)?(?:"
        + @"(?:set|correct|change)[ \t]+(?:the[ \t]+)?(?<englishCoordinate>" + Coordinate + @")[ \t]+of[ \t]+(?:the[ \t]+)?"
        + @"(?:weather[ \t]+location[ \t]+)?(?<englishTarget>" + Target + @")[ \t]+to"
        + @"|(?:setze|ändere|korrigiere)[ \t]+(?:den[ \t]+)?(?<germanCoordinate>" + Coordinate + @")[ \t]+(?:des[ \t]+wetterstandorts|von)[ \t]+"
        + @"(?<germanTarget>" + Target + @")[ \t]+auf)[ \t]+(?<value>[+-]?[0-9]+(?:[.,][0-9]+)?)[ \t]*[.!]?[ \t]*$";
    public const string MovePattern = @"^[ \t]*(?:(?:please|bitte)[ \t]+)?(?:"
        + @"move[ \t]+" + EnglishSubject
        + @"(?<englishTarget>" + MoveTarget + @")[ \t]+to"
        + @"|verschiebe[ \t]+" + GermanSubject
        + @"(?<germanTarget>" + MoveTarget + @")[ \t]+(?:nach|auf))[ \t]+(?<coordinates>[^\r\n!?]{1,120}?)[ \t]*[.!]?[ \t]*$";
    public const string RenamePattern = @"^[ \t]*(?:(?:please|bitte)[ \t]+)?(?:"
        + @"rename[ \t]+" + EnglishSubject + @"(?<englishTarget>" + RenameTarget + @")[ \t]+to[ \t]+"
        + LocationNamePattern + @"(?:[ \t]+and[ \t]+move(?:[ \t]+it)?[ \t]+to[ \t]+(?<renameCoordinates>[^\r\n!?]{1,120}?))?"
        + @"|benenne[ \t]+" + GermanSubject + @"(?<germanTarget>" + RenameTarget + @")[ \t]+in[ \t]+"
        + "(?<germanName>" + LocationNameValue + @")(?:[ \t]+um)?"
        + @"(?:[ \t]+und[ \t]+verschiebe(?:[ \t]+ihn)?[ \t]+(?:nach|auf)[ \t]+(?<germanRenameCoordinates>[^\r\n!?]{1,120}?))?"
        + @")[ \t]*[.!]?[ \t]*$";

    static readonly Regex Request = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));
    static readonly Regex Create = new(CreatePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));
    static readonly Regex Move = new(MovePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));
    static readonly Regex Rename = new(RenamePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));
    static readonly Regex EnglishRenameDelimiter = new(@"[ \t]+to[ \t]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));
    static readonly Regex GermanRenameDelimiter = new(@"[ \t]+in[ \t]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public static Match MatchRequest(string question) => question.Length <= 340 && question.IndexOfAny(['\r', '\n']) < 0
        ? Request.Match(question) : Match.Empty;

    public static Match MatchCreate(string question) => question.Length <= 340 && question.IndexOfAny(['\r', '\n']) < 0
        ? Create.Match(question) : Match.Empty;

    public static Match MatchMove(string question) => question.Length <= 340 && question.IndexOfAny(['\r', '\n']) < 0
        ? Move.Match(question) : Match.Empty;

    public static Match MatchRename(string question) => question.Length <= 340 && question.IndexOfAny(['\r', '\n']) < 0
        ? Rename.Match(question) : Match.Empty;

    public static (string Name, string NewName)? ReadNamedRename(Match rename)
    {
        if (!rename.Success || ReadTargetName(rename) is not { } target) return null;
        var english = rename.Groups["englishTarget"].Success;
        var source = rename.Groups[english ? "englishTarget" : "germanTarget"].Value.Trim();
        var destination = rename.Groups[english ? "name" : "germanName"].Value.Trim();
        var delimiter = english ? EnglishRenameDelimiter : GermanRenameDelimiter;
        // Quoting disambiguates names that themselves contain the rename separator.
        if (ContainsUnquotedDelimiter(source, delimiter) || ContainsUnquotedDelimiter(destination, delimiter)) return null;
        var name = destination.Trim('"', '“', '”', '„').Trim();
        return name.Length > 0 ? (target, name) : null;

        static bool ContainsUnquotedDelimiter(string name, Regex delimiter)
            => name.Length > 0 && name[0] is not ('"' or '„' or '“') && delimiter.IsMatch(name);
    }

    public static string? ReadTargetName(Match match)
    {
        var name = (match.Groups["englishTarget"].Value + match.Groups["germanTarget"].Value).Trim().Trim('"', '“', '”', '„').Trim();
        return name.Length > 0 ? name : null;
    }
}
