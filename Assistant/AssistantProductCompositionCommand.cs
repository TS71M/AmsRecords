using System.Text;
using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantProductCompositionCommand
{
    static readonly Regex MappingOptions = new(
        @"^(?:(?:what are (?:the )?|show (?:me )?(?:the )?|list (?:the )?)?(?:nutrient |mapping )?options (?:for|to map)|(?:welche |zeige (?:mir )?(?:die )?)(?:zuordnungsoptionen|nährstoffoptionen) für)\s+(?<target>[^\r\n]+?)[?.!]?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string? ReadMappingOptionsTarget(string question)
    {
        var match = MappingOptions.Match(question.Trim());
        if (!match.Success) return null;
        var target = match.Groups["target"].Value.Trim().Trim('"', '“', '”', '„', '\'').Trim();
        return target.Length is > 0 and <= 150 ? target.Normalize(NormalizationForm.FormKC) : null;
    }

    public static bool MatchesMappingOptionsTarget(string target, string label, string? code)
        => string.Equals(target, label.Trim().Normalize(NormalizationForm.FormKC), StringComparison.OrdinalIgnoreCase)
            || code is { Length: > 0 and <= 20 } && string.Equals(
                string.Concat(target.Where(character => !char.IsWhiteSpace(character))),
                code.Trim().Normalize(NormalizationForm.FormKC), StringComparison.OrdinalIgnoreCase);
}
