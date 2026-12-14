using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantWeatherWindowCommand
{
    public const string ReferencePattern = @"^\s*(?:for (?:that|the earlier|the previous) (?:rain-free |weather )?window|für dieses (?:regenfreie )?zeitfenster|für das frühere zeitfenster)[,:]?\s+(?:(?:use|verwende)\s+)?(?<limits>[^!?\r\n]{1,240}?)[.!?]?\s*$";

    public static Match MatchReference(string question)
        => question.Length <= 320 && question.IndexOfAny(['\r', '\n']) < 0
            ? Regex.Match(question, ReferencePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) : Match.Empty;
}
