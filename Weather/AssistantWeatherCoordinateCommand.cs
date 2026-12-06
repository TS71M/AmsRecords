using System.Text.RegularExpressions;

namespace AmsRecords.Weather;

public static class AssistantWeatherCoordinateCommand
{
    const string Target = @"[^\r\n!?]{1,100}?";
    public const string LatitudeLabels = "latitude|lat|breitengrad";
    public const string LongitudeLabels = "longitude|lon|lng|längengrad";
    const string Coordinate = LatitudeLabels + "|" + LongitudeLabels;
    public const string Pattern = @"^[ \t]*(?:(?:please|bitte)[ \t]+)?(?:"
        + @"(?:set|correct|change)[ \t]+(?:the[ \t]+)?(?<englishCoordinate>" + Coordinate + @")[ \t]+of[ \t]+(?:the[ \t]+)?"
        + @"(?:weather[ \t]+location[ \t]+)?(?<englishTarget>" + Target + @")[ \t]+to"
        + @"|(?:setze|ändere|korrigiere)[ \t]+(?:den[ \t]+)?(?<germanCoordinate>" + Coordinate + @")[ \t]+(?:des[ \t]+wetterstandorts|von)[ \t]+"
        + @"(?<germanTarget>" + Target + @")[ \t]+auf)[ \t]+(?<value>[+-]?[0-9]+(?:[.,][0-9]+)?)[ \t]*[.!]?[ \t]*$";

    static readonly Regex Request = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public static Match MatchRequest(string question) => question.Length <= 340 && question.IndexOfAny(['\r', '\n']) < 0
        ? Request.Match(question) : Match.Empty;

    public static string? ReadTargetName(Match match)
    {
        var name = (match.Groups["englishTarget"].Value + match.Groups["germanTarget"].Value).Trim().Trim('"', '“', '”', '„').Trim();
        return name.Length > 0 ? name : null;
    }
}
