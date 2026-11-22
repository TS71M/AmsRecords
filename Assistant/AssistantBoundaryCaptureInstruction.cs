using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public sealed record AssistantBoundaryCaptureLocation(string Surface, string Area, string Course);

public static class AssistantBoundaryCaptureInstruction
{
    public const string Pattern =
        """^\s*(?:(?:please|bitte)\s+)?(?:(?:(?:open|start)\s+(?:the\s+)?(?:surface\s+)?boundary\s+capture|(?:record|capture|draw|trace|map|start\s+drawing)\s+(?:(?:a|the)\s+)?(?:surface\s+)?boundary|öffne\s+(?:die\s+)?grenzerfassung|(?:erfasse|zeichne)\s+(?:die\s+)?(?:flächen)?grenze)(?:\s+(?:for|of|around|für|von|um)\s+(?<location>[^?;\r\n]{1,250}?))?|map\s+(?<mappedLocation>[^?;\r\n]{1,250}?))\s*[.!]?\s*$""";

    static readonly Regex Command = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool IsExplicit(string question) => Command.IsMatch(question);

    public static bool NamesLocation(string question) => ReadLocation(Command.Match(question)).Length > 0;

    public static bool Matches(string question, AssistantBoundaryCaptureLocation location)
    {
        var command = Command.Match(question);
        if (!command.Success) return false;
        var named = ReadLocation(command);
        if (named.Length == 0) return true;

        var surface = location.Surface?.Trim() ?? "";
        var area = location.Area?.Trim() ?? "";
        var course = location.Course?.Trim() ?? "";
        if (surface.Length == 0) return false;
        return Same(surface) || area.Length > 0 && (InArea($"{surface} in {area}") || InArea($"{surface} in the {area} area")
            || InArea($"{surface} im Bereich {area}")) || NamedCourse(surface);

        bool Same(string value) => string.Equals(named, value, StringComparison.OrdinalIgnoreCase);
        bool InArea(string value) => Same(value) || NamedCourse(value);
        bool NamedCourse(string value) => course.Length > 0 && (Same($"{value} on {course}") || Same($"{value} auf {course}"));
    }

    static string ReadLocation(Match command) => command.Groups["location"].Success
        ? command.Groups["location"].Value.Trim() : command.Groups["mappedLocation"].Value.Trim();
}
