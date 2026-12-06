using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public sealed record AssistantTaskMappingCommand(string Task, string? ComparableTask)
{
    public const string Pattern = @"^(?:(?:please\s+)?(?:map\s+(?:the\s+)?(?:task\s+)?(?<mapTask>[^?\r\n]+?)\s+to\s+(?:the\s+)?comparable\s+task\s+(?<comparable>[^?\r\n]+?)|clear\s+(?:the\s+)?comparable\s+task\s+mapping\s+for\s+(?<clearTask>[^?\r\n]+?))|(?:bitte\s+)?(?:ordne\s+(?:die\s+aufgabe\s+)?(?<mapGerman>[^?\r\n]+?)\s+(?:der\s+)?vergleichsaufgabe\s+(?<comparableGerman>[^?\r\n]+?)\s+zu|entferne\s+(?:die\s+)?vergleichsaufgabenzuordnung\s+für\s+(?<clearGerman>[^?\r\n]+?)))\.?$";

    static readonly Regex Instruction = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static AssistantTaskMappingCommand? Read(string question)
    {
        if (question.Length > 600) return null;
        var match = Instruction.Match(question.Trim());
        if (!match.Success) return null;
        static string Name(Group group) => group.Value.Trim().Trim('"', '\'', '“', '”', '„').Trim();
        var task = Name(match.Groups.Values.First(group => group.Name is ("mapTask" or "clearTask" or "mapGerman" or "clearGerman") && group.Success));
        var comparable = match.Groups["comparable"].Success ? match.Groups["comparable"] : match.Groups["comparableGerman"];
        var target = comparable.Success ? Name(comparable) : null;
        return task.Length is > 0 and <= 250 && target is not { Length: 0 or > 250 } ? new(task, target) : null;
    }
}
