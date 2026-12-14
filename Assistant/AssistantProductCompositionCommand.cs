using System.Text;
using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantProductCompositionCommand
{
    const string AdditionLead = """\s*(?:(?:please|bitte)\s+)?(?:add\s+(?:an?\s+)?(?<englishKind>nutrient|supplement|ingredient)|füge\s+(?:bitte\s+)?(?:den\s+|das\s+|die\s+)?(?<germanKind>nährstoff|zusatzstoff|inhaltsstoff|zutat))\s+(?<component>[^\r\n;?!]{1,240}?)\s+""";
    const string CurrentProduct = """(?:to\s+this\s+product|zu\s+diesem\s+produkt)""";
    const string NamedProduct = """(?:to\s+(?:the\s+)?product|(?:zu\s+(?:dem\s+)?|zum\s+)produkt)\s+(?:["“„](?<quotedProduct>[^"“”„\r\n]{1,150})["“”]|(?<namedProduct>[^"“”„\r\n;?!]{1,150}?))""";
    const string AdditionEnd = """(?:\s+hinzu)?[.!]?\s*""";
    const string AdditionPattern = AdditionLead + "(?:(?<currentProduct>" + CurrentProduct + ")|" + NamedProduct + ")" + AdditionEnd;
    public const string BrowserAdditionPattern = "^" + AdditionPattern + "$";

    static readonly Regex Addition = new(
        @"\A" + AdditionPattern + @"\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static (string Kind, string Component, string? Product)? ReadAddition(string question)
    {
        var match = Addition.Match(question);
        if (!match.Success || match.Groups["component"].Value.Trim() is not { Length: > 0 } component) return null;
        var label = match.Groups["englishKind"].Success ? match.Groups["englishKind"].Value : match.Groups["germanKind"].Value;
        var kind = label.ToLowerInvariant() is "nutrient" or "nährstoff" ? "nutrient" : "supplement";
        if (match.Groups["currentProduct"].Success) return (kind, component, null);
        var product = (match.Groups["quotedProduct"].Success ? match.Groups["quotedProduct"].Value : match.Groups["namedProduct"].Value).Trim();
        return product.Length > 0 ? (kind, component, product) : null;
    }

    static readonly Regex ExplicitDeclaration = new(
        """\A(?:named\s+)?(?<name>"[^"\r\n]{1,150}"|“[^”\r\n]{1,150}”|„[^“\r\n]{1,150}“|[^"“”„\r\n,]{1,150}?)\s+(?:at|mit)\s+(?<declaration>[^\r\n]{1,80})\z""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static (string Name, string Declaration)? ReadExplicitDeclaration(string component)
    {
        var match = ExplicitDeclaration.Match(component);
        if (!match.Success) return null;
        var name = match.Groups["name"].Value.Trim().Trim('"', '“', '”', '„').Trim();
        return name.Length is > 0 and <= 150
            && !Regex.IsMatch(name, @"\b(?:or|oder)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            ? (name, match.Groups["declaration"].Value) : null;
    }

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
