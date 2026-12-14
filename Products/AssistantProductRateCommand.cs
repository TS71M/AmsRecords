using Lib.Enums;
using Lib.Utilities;
using Lib.Planning;
using System.Text.RegularExpressions;
using AgronomyUnit = Lib.Enums.Units;

namespace AmsRecords.Products;

public sealed record AssistantProductRateCommand(string? Product, string? From, string? To)
{
    public (string Us, string Imperial)? SourceSystems { get; init; }
    public (string Us, string Imperial)? DestinationSystems { get; init; }
    public bool CanSetUnitsWithZeroRates { get; init; }

    static readonly string Numerator = UnitPattern(UnitTypes.Mass, UnitTypes.Volume, "kilogramm", "gramm");
    const string UnitSeparator = FertilizerApplicationRateUnitResolver.ObservedRateSeparatorPattern;
    static readonly string Area = UnitPattern(UnitTypes.Surface, ["hektar", "quadratmeter"]);
    static readonly string RateUnit = Numerator + UnitSeparator + Area;
    const string EnglishVerb = @"(?:change|convert|switch|set)\s+";
    const string EnglishRate = @"(?:application\s+)?rate(?:\s+(?:setting|units?))?";
    const string EnglishLead = EnglishVerb + @"(?:the\s+)?" + EnglishRate + @"\s+(?:of|for|from|on)\s+";
    const string GermanRate = @"(?:ändere|stelle|setze)\s+(?:bitte\s+)?(?:die\s+)?(?:(?:einheit\s+der\s+)?aufwandmenge|aufwandmengeneinheit)";
    const string GermanLead = GermanRate + @"\s+(?:für|von|bei)\s+";
    const string CurrentProduct = EnglishVerb + @"this\s+product['’]s\s+" + EnglishRate
        + "|" + EnglishLead + @"this\s+product|" + GermanLead + @"dies(?:es|em)\s+produkt"
        + "|" + EnglishVerb + @"(?:the\s+)?" + EnglishRate + "|" + GermanRate;
    const string SourceSeparator = @"\s+(?:from|von)\s+";
    const string QuotedProduct = @"""[^""\r\n]+""|“[^”\r\n]+”|„[^“”\r\n]+[“”]";
    const string PossessiveProduct = @"(?<possessiveProduct>" + QuotedProduct + @"|[^;\r\n!?]+?)['’]s\s+(?:application\s+)?rate\s+units?";
    const string RequestLead = @"(?:(?:can|could|would)\s+you\s+)?(?:(?:please|bitte)[ ,]+)?";
    const string NamedLead = "(?:" + EnglishLead + @"(?:the\s+)?product|" + GermanLead + @"(?:das\s+|dem\s+)?produkt)\s+";
    const string ExplicitProduct = @"(?:" + QuotedProduct + @"|(?:(?!\b(?:from|von|to|auf)\b)[^"";\r\n!?])+?)";
    static readonly string DirectProductRateChange = @"|(?:(?:change|convert|switch)\s+(?:the\s+)?product\s+(?<directProduct>"
        + ExplicitProduct + @")|(?:ändere|stelle)\s+(?:bitte\s+)?(?:bei\s+)?produkt\s+(?<germanDirectProduct>"
        + ExplicitProduct + @")(?:\s+die\s+aufwandmengeneinheit)?)"
        + SourceSeparator + "(?<directFrom>" + RateUnit + ")";
    public static readonly string Pattern = @"^\s*" + RequestLead + @"(?:(?<current>" + CurrentProduct
        + @")(?:" + SourceSeparator + "(?<currentFrom>" + RateUnit + @"))?|(?:" + EnglishLead + @"(?:the\s+)?product|"
        + GermanLead + @"(?:das\s+|dem\s+)?produkt)\s+(?:(?<product>[^;\r\n!?]+?)" + SourceSeparator + "(?<from>" + RateUnit
        + @")|(?<destinationProduct>" + QuotedProduct + @"|(?:(?!\b(?:from|von)\b)[^"";\r\n!?])+?))"
        + @"|(?:set|change|convert|switch)\s+(?:(?:the\s+)?product\s+)?" + PossessiveProduct
        + @"(?:" + SourceSeparator + "(?<possessiveFrom>" + RateUnit + @"))?" + DirectProductRateChange + @")\s+(?:to|auf)\s+(?<to>"
        + RateUnit + @")(?:\s+um)?\s*[.!?]?\s*$";
    const string EnglishUnitChange = EnglishVerb + @"(?:the\s+)?(?:application\s+)?rate\s+units?";
    const string GermanUnitChange = @"(?:ändere|stelle|setze)\s+(?:bitte\s+)?(?:die\s+)?(?:aufwandmengeneinheit|einheit\s+der\s+aufwandmenge)";
    const string PendingUnitProductName = QuotedProduct
        + @"|(?:(?!\b(?:(?:from|von|to|auf)\b|(?:and|und)\s+(?:change|set|update|save|ändere|speichere)\b))[^"";\r\n!?])+?";
    public static readonly string MissingDestinationPattern = @"^\s*" + RequestLead + @"(?:(?<current>" + CurrentProduct
        + ")" + SourceSeparator + "(?<currentFrom>" + RateUnit + ")|" + NamedLead + @"(?<product>[^;\r\n!?]+?)"
        + SourceSeparator + "(?<from>" + RateUnit + @")|(?<currentUnits>" + EnglishUnitChange
        + @"(?:\s+(?:of|for|on)\s+this\s+product)?|" + EnglishVerb + @"this\s+product['’]s\s+(?:application\s+)?rate\s+units?|"
        + GermanUnitChange + @"(?:\s+(?:für|bei)\s+dies(?:es|em)\s+produkt)?)|(?:" + EnglishUnitChange
        + @"\s+(?:of|for|on)\s+(?:the\s+)?product|" + GermanUnitChange + @"\s+(?:für|bei)\s+(?:das\s+|dem\s+)?produkt)\s+"
        + "(?<pendingUnitProduct>" + PendingUnitProductName + @"))(?:\s+(?:to|auf|um))?\s*[.!?]?\s*$";
    const string VolumeSystem = @"(?:US|U\.S\.|Imperial|UK)";
    static readonly string DestinationChoice = "(?:" + RateUnit + "|" + VolumeSystem + ")";
    public static readonly string DestinationReplyPattern = @"^\s*(?:use\s+(?<to>" + DestinationChoice + @")\s+for\s+that\s+rate\s+change"
        + @"|verwende\s+(?<toGerman>" + DestinationChoice + @")\s+für\s+diese\s+aufwandmengenänderung)\s*[.!]?\s*$";
    public static readonly string ImmediateDestinationReplyPattern = @"^\s*(?:(?:to|auf)\s+)?(?<to>" + DestinationChoice + @")\s*[.!]?\s*$";

    public const string ProductReplyPattern = @"^\s*(?:use\s+(?:(?<current>this\s+product)|product\s+(?<name>[^;!?\r\n]{1,150}?))\s+for\s+that\s+rate\s+change"
        + @"|verwende\s+(?:(?<currentGerman>dieses\s+produkt)|produkt\s+(?<germanName>[^;!?\r\n]{1,150}?))\s+für\s+diese\s+aufwandmengenänderung)\s*[.!]?\s*$";

    public const string ImmediateProductReplyPattern = @"^\s*(?:(?<current>this\s+product)|(?<currentGerman>dieses\s+produkt)"
        + @"|(?:the\s+product\s+is|das\s+produkt\s+(?:ist|heißt))\s+(?<name>[^;!?\r\n]{1,150}?))\s*[.!]?\s*$";

    static readonly Regex OpenUpdatedProduct = new(
        @"\A[ \t]*(?:(?:please|bitte)[ \t]+)?(?:open[ \t]+(?:the[ \t]+)?updated[ \t]+product|öffne[ \t]+das[ \t]+aktualisierte[ \t]+produkt)[.!?]?[ \t]*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool WantsUpdatedProduct(string question) => question.Length <= 100 && OpenUpdatedProduct.IsMatch(question);

    public static (string? Name, bool UseOpenProduct)? ReadProductReply(string question, bool allowImmediateReply = false)
    {
        if (question.IndexOfAny(['\r', '\n']) >= 0) return null;
        const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        var match = Regex.Match(question, ProductReplyPattern, options);
        if (!match.Success && allowImmediateReply)
            match = Regex.Match(question, ImmediateProductReplyPattern, options);
        if (!match.Success) return null;
        if (match.Groups["current"].Success || match.Groups["currentGerman"].Success) return (null, true);
        var name = (match.Groups["name"].Success ? match.Groups["name"].Value : match.Groups["germanName"].Value)
            .Trim().Trim('"', '“', '”', '„').Trim();
        return name.Length > 0 ? (name, false) : null;
    }

    public static AssistantProductRateCommand? Parse(string question)
    {
        if (question.IndexOfAny(['\r', '\n']) >= 0) return null;
        const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        var match = Regex.Match(question, Pattern, options);
        if (!match.Success) match = Regex.Match(question, MissingDestinationPattern, options);
        if (!match.Success) return null;
        var current = match.Groups["current"].Success || match.Groups["currentUnits"].Success;
        var namedProduct = match.Groups["possessiveProduct"];
        var directProduct = match.Groups["directProduct"].Success ? match.Groups["directProduct"] : match.Groups["germanDirectProduct"];
        var product = current ? null : (namedProduct.Success ? namedProduct
                : directProduct.Success ? directProduct
                : match.Groups["product"].Success ? match.Groups["product"]
                : match.Groups["pendingUnitProduct"].Success ? match.Groups["pendingUnitProduct"] : match.Groups["destinationProduct"])
            .Value.Trim().Trim('"', '\'', '“', '”', '„').Trim();
        var source = match.Groups[current ? "currentFrom" : namedProduct.Success ? "possessiveFrom" : directProduct.Success ? "directFrom" : "from"];
        var from = source.Success ? ReadUnit(source.Value) : null;
        var sourceSystems = source.Success && from is null ? ReadVolumeSystems(source.Value) : null;
        var destination = match.Groups["to"];
        var to = destination.Success ? ReadUnit(destination.Value) : null;
        var destinationSystems = destination.Success && to is null ? ReadVolumeSystems(destination.Value) : null;
        return (product is null || product.Length is > 0 and <= 150)
            && (!source.Success || from is not null || sourceSystems.HasValue)
            && (!destination.Success || to is not null || destinationSystems.HasValue)
            ? new(product, from, to)
            {
                SourceSystems = sourceSystems,
                DestinationSystems = destinationSystems,
                CanSetUnitsWithZeroRates = !source.Success && Regex.IsMatch(question, @"^\s*" + RequestLead + @"(?:set|setze)\s+", options)
            } : null;
    }

    public static string? ReadDestinationReply(string question, bool allowImmediateReply)
    {
        if (question.IndexOfAny(['\r', '\n']) >= 0) return null;
        const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        var match = Regex.Match(question, DestinationReplyPattern, options);
        if (!match.Success && allowImmediateReply)
            match = Regex.Match(question, ImmediateDestinationReplyPattern, options);
        if (!match.Success) return null;
        var value = match.Groups["to"].Success ? match.Groups["to"].Value : match.Groups["toGerman"].Value;
        return value.ToUpperInvariant() switch { "US" or "U.S." => "US", "IMPERIAL" or "UK" => "Imperial", _ => ReadUnit(value) };
    }

    static (string Us, string Imperial)? ReadVolumeSystems(string unit)
    {
        var parts = Regex.Split(unit.Trim(), UnitSeparator, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (parts.Length != 2 || !AgronomyUnitCatalog.IsUnqualifiedLiquidUnit(parts[0])
            || AgronomyUnitCatalog.Find(Normalize(parts[1]), UnitTypes.Surface) is not { } area)
            return null;
        var (us, imperial) = AgronomyUnitCatalog.Find(parts[0], UnitTypes.Volume)?.Id switch
        {
            AgronomyUnit.gal => (AgronomyUnit.gal, AgronomyUnit.imp_gal),
            AgronomyUnit.fl_oz => (AgronomyUnit.fl_oz, AgronomyUnit.imp_fl_oz),
            _ => ((AgronomyUnit?)null, (AgronomyUnit?)null)
        };
        var usRate = FertilizerRateDefinitions.All.SingleOrDefault(rate => rate.Numerator == us && rate.Surface == area.Id);
        var imperialRate = FertilizerRateDefinitions.All.SingleOrDefault(rate => rate.Numerator == imperial && rate.Surface == area.Id);
        return usRate is not null && imperialRate is not null ? (usRate.Label, imperialRate.Label) : null;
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
        var parts = Regex.Split(unit.Trim(), UnitSeparator, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (parts.Length != 2) return null;
        return FertilizerApplicationRateUnitResolver.ResolveObservedRate($"{Normalize(parts[0])}/{Normalize(parts[1])}")?.Label;
    }

    static string Normalize(string value) => value.ToLowerInvariant() switch
    {
        "kilogramm" => "kg", "gramm" => "g", "hektar" => "ha", "quadratmeter" => "m2", _ => value
    };
}
