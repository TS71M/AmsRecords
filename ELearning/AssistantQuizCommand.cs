using System.Text;
using System.Text.RegularExpressions;

namespace AmsRecords.ELearning;

public static class AssistantQuizCommand
{
    public const string Pattern = @"^\s*(?:(?:please\s+)?(?:start|take|begin)\s+(?:the\s+)?(?<english>[^\r\n.!?;]{1,120}?)\s+quiz(?:\s+please)?|(?:bitte\s+)?(?:starte|beginne)\s+(?:(?:das|den)\s+)?(?:quiz\s+(?:(?:zu|zum|zur|über)\s+)?(?<german>[^\r\n.!?;]{1,120}?)|(?<germanPrefix>[^\r\n.!?;]{1,120}?)\s+quiz)(?:\s+bitte)?)\s*[.!]?\s*$";

    public static string? Read(string text)
    {
        var match = Regex.Match(text, Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var name = match.Groups["english"].Value + match.Groups["german"].Value + match.Groups["germanPrefix"].Value;
        return Normalize(name) is "a" or "any" or "the" or "das" or "den" or "ein" or "einen" or "" ? null : name.Trim();
    }

    public static bool IsRecommendation(string name)
        => Normalize(name) is "my recommended" or "recommended" or "empfohlene" or "mein empfohlenes";

    public static string Normalize(string name)
        => string.Join(' ', Regex.Matches(name.Normalize(NormalizationForm.FormKC).ToLowerInvariant(), @"[\p{L}\p{N}]+")
            .Select(word => word.Value));
}
