using Lib.Enums;
using Lib.Utilities;
using Lib.Planning;
using System.Text.RegularExpressions;

namespace AmsRecords.Products;

public sealed record AssistantProductRateCommand(string? Product, string? From, string To)
{
    static readonly string Numerator = UnitPattern(UnitTypes.Mass, UnitTypes.Volume, "kilogramm", "gramm");
    const string UnitSeparator = @"(?:\s*/\s*|\s+(?:per|pro|je)\s+)";
    static readonly string Area = UnitPattern(UnitTypes.Surface, ["hektar", "quadratmeter"]);
    static readonly string RateUnit = Numerator + UnitSeparator + Area;
    const string EnglishVerb = @"(?:change|convert|switch)\s+";
    const string EnglishRate = @"(?:application\s+)?rate(?:\s+(?:setting|units?))?";
    const string EnglishLead = EnglishVerb + @"(?:the\s+)?" + EnglishRate + @"\s+(?:of|for|from|on)\s+";
    const string GermanLead = @"(?:ändere|stelle)\s+(?:bitte\s+)?(?:die\s+)?(?:einheit\s+der\s+)?aufwandmenge\s+(?:für|von|bei)\s+";
    const string CurrentProduct = EnglishVerb + @"this\s+product['’]s\s+" + EnglishRate
        + "|" + EnglishLead + @"this\s+product|" + GermanLead + @"dies(?:es|em)\s+produkt";
    const string SourceSeparator = @"\s+(?:from|von)\s+";
    public static readonly string Pattern = @"^\s*(?:(?:please|bitte)[ ,]+)?(?:(?<current>" + CurrentProduct
        + @")(?:" + SourceSeparator + "(?<currentFrom>" + RateUnit + @"))?|(?:" + EnglishLead + @"(?:the\s+)?product|"
        + GermanLead + @"(?:das\s+|dem\s+)?produkt)\s+(?:(?<product>[^;\r\n!?]+?)" + SourceSeparator + "(?<from>" + RateUnit
        + @")|(?<destinationProduct>""[^""\r\n]+""|(?:(?!\b(?:from|von)\b)[^"";\r\n!?])+?)))\s+(?:to|auf)\s+(?<to>"
        + RateUnit + @")(?:\s+um)?\s*[.!]?\s*$";

    public static AssistantProductRateCommand? Parse(string question)
    {
        var match = Regex.Match(question, Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var current = match.Groups["current"].Success;
        var product = current ? null : (match.Groups["product"].Success ? match.Groups["product"] : match.Groups["destinationProduct"])
            .Value.Trim().Trim('"', '\'', '“', '”', '„').Trim();
        var source = match.Groups[current ? "currentFrom" : "from"];
        var from = source.Success ? ReadUnit(source.Value) : null;
        var to = ReadUnit(match.Groups["to"].Value);
        return (product is null || product.Length is > 0 and <= 150) && (!source.Success || from is not null) && to is not null
            ? new(product, from, to) : null;
    }

    static string UnitPattern(UnitTypes type, params string[] extra)
        => UnitPattern([type], extra);

    static string UnitPattern(UnitTypes first, UnitTypes second, params string[] extra)
        => UnitPattern([first, second], extra);

    static string UnitPattern(UnitTypes[] types, string[] extra)
        => "(?:" + string.Join("|", AgronomyUnitCatalog.All.Where(x => types.Contains(x.Type))
            .SelectMany(x => x.Aliases.Prepend(x.Symbol)).Concat(extra).Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(x => x.Length).Select(x => Regex.Escape(x).Replace("2", @"(?:²|\^?2)").Replace("3", @"(?:³|\^?3)"))) + ")";

    static string? ReadUnit(string unit)
    {
        var parts = Regex.Split(unit.ToLowerInvariant(), UnitSeparator);
        if (parts.Length != 2) return null;
        string Normalize(string value) => value switch { "kilogramm" => "kg", "gramm" => "g", "hektar" => "ha", "quadratmeter" => "m2", _ => value };
        if (!FertilizerApplicationRateUnitResolver.TryResolve(Normalize(parts[0]), Normalize(parts[1]), out var rate)) return null;
        var definition = FertilizerRateDefinitions.Get(rate);
        return AgronomyUnitCatalog.Get(definition.Numerator).Symbol.ToLowerInvariant() + "/"
            + AgronomyUnitCatalog.Get(definition.Surface).Symbol.Replace("2", "²");
    }
}
