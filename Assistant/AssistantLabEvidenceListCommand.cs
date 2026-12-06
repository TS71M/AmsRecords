using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantLabEvidenceListCommand
{
    public const string Pattern = @"^(?:(?:please|bitte)\s+)?(?:which\s+(?:saved\s+)?(?:lab\s+)?reports?\s+did\s+you\s+use(?:\s+for\s+(?:that|the)\s+(?:advice|recommendation))?|welche\s+(?:gespeicherten\s+)?(?:laborberichte|berichte)\s+hast\s+du\s+verwendet)[.!?]?$";

    public static bool Matches(string question)
        => Regex.IsMatch(question.Trim(), Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
