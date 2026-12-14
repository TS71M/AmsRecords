using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantGddCourseReplyCommand
{
    public const string PrefixPattern = @"^\s*(?:GDD\s+course|GDD[ -]Anlage)(?:\s*:\s*|\s+)";
    static readonly Regex Prefix = new(PrefixPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool IsExplicitReply(string question) => question.Length <= 160 && Prefix.IsMatch(question);

    public static (string? Course, bool Explicit)? Read(string question)
    {
        if (question.Length > 160) return null;
        var prefix = Prefix.Match(question);
        var reply = AssistantSavedTurfLookupCommand.ReadShortCourseAnswer(prefix.Success ? question[prefix.Length..] : question);
        return reply is { } choice ? (choice.Course, prefix.Success || choice.Explicit) : null;
    }
}
