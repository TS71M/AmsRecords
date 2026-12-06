using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.ApplicationPlanner;

public static class AssistantPlanProductAdditionCommand
{
    public const string StockUnitPrompt = "Is that a quantity or a pack count? Reply with a unit like kg, or with a pack type like bags or containers of 5 L.";
    public const string StockBalancePrompt = "Give one exact stock balance with its unit. Reply for example with Stock balance: 25 kg.";
    public const string StockPackSizePrompt = "What is the size of each pack? Reply for example with Pack size: 20 kg.";
    public const string StockReviewPrepared = "Review the selected product and prefilled stock balance, then preview and confirm the addition.";
    public const string StockBalanceReply = @"^(?:stock balance|lagerbestand)\s*:\s*(?<balance>[^?!;\r\n]{1,120}?)[.!]?\s*$";
    public const string StockPackSizeReply = @"^(?:pack size|gebindegröße)\s*:\s*(?<size>[^?!;\r\n]{1,100}?)[.!]?\s*$";
    const string PackageUnitPattern = @"(?:bags?|containers?|packs?|packages?|bottles?|jugs?|canisters?|sacks?|sack|säcken?|gebinden?|kanistern?|flaschen?|behältern?)";
    const string PackSizeConnector = @"(?:of|at|each|à|zu|mit|je|jeweils)";
    public const string StockUnitReply = @"^(?:(?<explicit>stock unit|lagereinheit)\s*:\s*)?(?<unit>(?<sized>"
        + PackageUnitPattern + @"\s+" + PackSizeConnector + @"\s+[^?!;\r\n]{1,80}?)|[\p{L}][\p{L} ()]{0,23})[.!]?\s*$";
    static readonly Regex UnitReply = new(StockUnitReply,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    const string PerPack = @"(?:each|apiece|jeweils|(?:per|pro)\s+" + PackageUnitPattern + ")";
    const string NumericPackSize = @"[0-9]+(?:[.,][0-9]+)?";
    const string SpokenPackSize = "(?:" + AssistantSpokenNumbers.DecimalPhrasePattern
        + "|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    public const string ShortStockPackSizeReply = @"^(?:(?:each\s+" + PackageUnitPattern + @"\s+(?:weighs|holds|contains|is)"
        + @"|they\s+(?:weigh|hold|contain|are)"
        + @"|(?:jeder|jede|jedes)\s+" + PackageUnitPattern + @"\s+(?:wiegt|fasst|enthält|hat)"
        + @"|sie\s+(?:wiegen|fassen|enthalten|haben))\s+)?"
        + @"(?<size>(?:" + NumericPackSize + @"\s*|" + SpokenPackSize
        + @"\s+)[\p{L}][\p{L} ()]{0,23}?)(?:\s+" + PerPack + @")?[.!]?\s*$";
    const string PackageStockBody = @"(?<count>[0-9]{1,9}|" + AssistantSpokenNumbers.CardinalPhrasePattern
        + @")(?:\s+(?:(?<sizeBefore>" + NumericPackSize + "|" + SpokenPackSize
        + @")[ \t-]+(?<unitBefore>(?:(?!\b(?:per|pro)\b)[\p{L} ]){1,24}?)[ \t-]+)?"
        + @"(?<package>" + PackageUnitPattern + @")(?:(?:\s+" + PackSizeConnector + @"\s+(?:(?:je|jeweils)\s+)?|,\s*|\s+(?=\d))"
        + @"(?:(?:each\s+)?(?:weighing|holding|containing|weighs|holds|contains)\s+)?(?<sizeAfter>[^?!;\r\n]+?)"
        + @"(?:\s+" + PerPack + @")?,?)?"
        + @"|[ \t]*[x×][ \t]*(?<multiplierSize>[^?!;\r\n]+?))";
    public const string PackageStockPattern = "^" + PackageStockBody + @"[.!]?\s*$";
    static readonly Regex PackageStock = new(PackageStockPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    public const string PackageStockPhrasingPattern =
        @"^(?:(?:i|we)\s+have|ich\s+habe|wir\s+haben)\s+|\s+(?:in\s+stock|auf\s+lager)[.!]?$";
    static readonly Regex PackageStockPhrasing = new(PackageStockPhrasingPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool IsPackageUnit(string value) => Regex.IsMatch(value.Trim(), @"\A" + PackageUnitPattern + @"\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool IsSizedPackageUnit(string value) => UnitReply.Match(value.Trim()).Groups["sized"].Success;

    public static (string Count, string Package, string? Size)? ReadPackageStock(string stated)
    {
        var match = PackageStock.Match(stated.Trim());
        if (!match.Success || match.Groups["sizeBefore"].Success && match.Groups["sizeAfter"].Success) return null;
        var size = match.Groups["sizeBefore"].Success
            ? $"{match.Groups["sizeBefore"].Value} {match.Groups["unitBefore"].Value.Trim()}"
            : match.Groups["sizeAfter"] is { Success: true } suffix ? suffix.Value
            : match.Groups["multiplierSize"] is { Success: true } multiplier ? multiplier.Value : null;
        var package = match.Groups["package"];
        return (match.Groups["count"].Value, package.Success ? package.Value : "packs", size);
    }

    public static string? ReadPackageStockReply(string question)
    {
        if (question.Length > 150) return null;
        var stock = PackageStockPhrasing.Replace(question.Trim(), "");
        return ReadPackageStock(stock) is not null ? stock : null;
    }

    public static (string Value, bool UnitOnly, bool Explicit, bool PackSizeOnly)? ReadStockReply(string question, bool awaitingPackSize = false)
    {
        if (question.Length > 150) return null;
        const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        var balance = Regex.Match(question.Trim(), StockBalanceReply, options, TimeSpan.FromMilliseconds(100));
        if (balance.Success) return (balance.Groups["balance"].Value.Trim(), false, true, false);
        var packageSize = Regex.Match(question.Trim(), StockPackSizeReply, options, TimeSpan.FromMilliseconds(100));
        if (packageSize.Success) return (packageSize.Groups["size"].Value.Trim(), false, true, true);
        if (AssistantPlannerStockCommand.ReadBalance(question) is { } stated)
            return (stated, false, false, false);
        if (ReadPackageStockReply(question) is { } packages) return (packages, false, false, false);
        if (awaitingPackSize)
        {
            var shortSize = Regex.Match(question.Trim(), ShortStockPackSizeReply, options, TimeSpan.FromMilliseconds(100));
            if (shortSize.Success) return (shortSize.Groups["size"].Value.Trim(), false, false, true);
        }
        var unit = UnitReply.Match(question.Trim());
        return unit.Success ? (unit.Groups["unit"].Value.Trim(), true, unit.Groups["explicit"].Success, false) : null;
    }

    public const string ChoicesQuestion = @"^(?:(?:which|what)\s+products\s+(?:can\s+(?:i|we)\s+add|are\s+available\s+to\s+add)(?:\s+to\s+(?:this|the|our)\s+(?:fertili[sz]er\s+)?plan)?"
        + @"|welche\s+produkte\s+kann\s+ich\s+(?:(?:zu\s+diesem|zum)\s+(?:dünge)?plan\s+)?hinzufügen)[.!?]?$";

    public static bool AsksForChoices(string question) => Regex.IsMatch(question.Trim(), ChoicesQuestion,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    const string Product = @"(?:\x22[^\x22\r\n]{1,220}\x22|“[^”\r\n]{1,220}”|„[^“\r\n]{1,220}“|[^\x22“”„!?;,\r\n]{1,220}?)";
    const string Zone = @"[^!?;,\r\n]{1,100}?";
    const string PlanTarget = @"(?:(?:this|the|our)\s+)?(?:(?:fertili[sz]er\s+)?plan|used\s+products)";
    public const string ProductNamePattern = """(?:"(?<name>[^"\r\n]{1,220})"|“(?<name>[^”\r\n]{1,220})”|„(?<name>[^“\r\n]{1,220})“|(?<name>[^.!?;,"“”„\r\n]{1,220}?))""";
    public const string NamedAddition = @"^(?:(?:please\s+)?add\s+(?:product\s+)?" + ProductNamePattern
        + @"(?:\s+to\s+" + PlanTarget + @")?|(?:bitte\s+)?füge\s+(?:das\s+produkt\s+)?"
        + ProductNamePattern + @"\s+(?:zum\s+(?:dünge)?plan\s+)?hinzu)[.!]?\s*$";

    public const string StockSuffix = @"\b(?:with|mit)\s+(?:[^?!;\r\n]{1,120}?\s+(?:in\s+stock|of\s+stock|auf\s+lager)|"
        + PackageStockBody + @")[.!]?\s*$";
    const string StockAddition = @"^(?:(?:please\s+)?add\s+(?:product\s+)?" + ProductNamePattern + @"(?:\s+to\s+" + PlanTarget + @")?"
        + @"\s+with\s+(?<stock>[^?!;\r\n]{1,120}?)\s+(?:in|of)\s+stock|(?:bitte\s+)?füge\s+(?:das\s+produkt\s+)?"
        + ProductNamePattern + @"(?:\s+zum\s+(?:dünge)?plan)?\s+hinzu\s*,?\s+mit\s+(?<stock>[^?!;\r\n]{1,120}?)\s+auf\s+lager)[.!]?\s*$";
    const string ShortPackageAddition = @"^(?:(?:please\s+)?add\s+(?:product\s+)?" + ProductNamePattern + @"(?:\s+to\s+" + PlanTarget + @")?\s+with"
        + @"|(?:bitte\s+)?füge\s+(?:das\s+produkt\s+)?" + ProductNamePattern + @"(?:\s+zum\s+(?:dünge)?plan)?\s+hinzu\s*,?\s+mit)"
        + @"\s+(?<stock>" + PackageStockBody + @")[.!]?\s*$";
    public const string PackQualifiedAddition = @"^(?:(?:please\s+)?add\s+(?:product\s+)?" + ProductNamePattern
        + @"\s+in\s+(?<pack>[^?!;\r\n]{1,60}?)\s+" + PackageUnitPattern + @"\s+to\s+" + PlanTarget
        + @"(?:\s+with\s+(?<stock>[^?!;\r\n]{1,120}?)\s+(?:in|of)\s+stock)?|(?:bitte\s+)?füge\s+(?:das\s+produkt\s+)?" + ProductNamePattern
        + @"\s+im\s+gebinde\s+zu\s+(?<pack>[^?!;\r\n]{1,60}?)\s+zum\s+(?:dünge)?plan\s+hinzu"
        + @"(?:\s*,?\s+mit\s+(?<stock>[^?!;\r\n]{1,120}?)\s+auf\s+lager)?)[.!]?\s*$";
    static readonly Regex PackAddition = new(PackQualifiedAddition,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static (string Name, string Pack, string? Stock)? ReadPackAddition(string question)
    {
        if (question.Length > 380 || PlannerAlternativeScheduleCommand.ReferencesAttachment(question)) return null;
        var match = PackAddition.Match(question.Trim());
        return match.Success && match.Groups["name"].Value.Trim() is { Length: > 0 } name
            ? (name, match.Groups["pack"].Value.Trim(), match.Groups["stock"] is { Success: true } stock ? stock.Value.Trim() : null)
            : null;
    }

    public static string? ReadProductName(string question)
    {
        if (ReadPackAddition(question) is { } packaged) return packaged.Name;
        if (question.Length > 280 || PlannerAlternativeScheduleCommand.ReferencesAttachment(question)) return null;
        if (ReadWithStock(question) is { } stocked) return stocked.Name;
        var name = Regex.Match(question.Trim(), NamedAddition, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100)).Groups["name"].Value.Trim();
        return name.Length > 0 ? name : null;
    }

    public static (string Name, string Stock)? ReadWithStock(string question)
    {
        if (question.Length > 280 || PlannerAlternativeScheduleCommand.ReferencesAttachment(question)) return null;
        const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        var trimmed = question.Trim();
        var match = Regex.Match(trimmed, StockAddition, options, TimeSpan.FromMilliseconds(100));
        if (!match.Success)
            match = Regex.Match(trimmed, ShortPackageAddition, options, TimeSpan.FromMilliseconds(100));
        return match.Success && match.Groups["name"].Value.Trim() is { Length: > 0 } name
            ? (name, match.Groups["stock"].Value.Trim()) : null;
    }

    public const string ZonedAddition = @"^(?:(?:please\s+)?add\s+(?:product\s+)?(?<product>" + Product
        + @")\s+to\s+(?:(?:the\s+)?(?:zone|area)\s+|(?!" + PlanTarget + @"\s*[.!]?\s*$))(?<zone>" + Zone
        + @")|(?:bitte\s+)?füge\s+(?:das\s+produkt\s+)?(?<productDe>" + Product
        + @")\s+(?:(?:zur|der)\s+(?:zone|fläche)\s+|zu\s+)(?<zoneDe>" + Zone + @")\s+hinzu)[.!]?\s*$";

    public const string ZoneChangeVerb = @"(?:add|remove|füge|entferne)";
    public const string ZoneChangeSeparator = @"(?:\s*;\s*|\s*,?\s+(?:and|und)\s+)(?=" + ZoneChangeVerb + @"\s+)";
    public const string ZoneChangeBatch = @"^(?:(?:please|bitte)\s+)?(?:(?:in|for|für)\s+(?<zone>[^,;\r\n]{1,100}?)(?:\s*,\s*|\s+(?="
        + ZoneChangeVerb + @"\s+))|(?<also>also|zusätzlich)\s+)(?<changes>[^\r\n]{1,510}?)\s*[.!]?\s*$";
    const string ZoneChanges = "(?<changes>" + ZoneChangeVerb + @"\s+[^\r\n]{1,510}?" + ZoneChangeSeparator + @"[^\r\n]{1,510}?)";
    const string ZoneChangesLead = @"^(?:(?:please|bitte)\s+)?";
    public const string UnscopedZoneChangeBatch = ZoneChangesLead + ZoneChanges + @"[.!]?\s*$";
    public const string TrailingZoneChangeBatch = ZoneChangesLead + ZoneChanges + @"\s+(?:on|in|for|auf|für)\s+"
        + @"(?:(?:the\s+)?(?:treatment\s+)?(?:zone|area|fläche)\s+)?(?<zone>[^.!?;,\x22“”„\r\n]{1,100}?"
        + @"|\x22[^\x22\r\n]{1,100}\x22|[“„][^“”\r\n]{1,100}[“”])[.!]?\s*$";
    public const string ZoneChangeZonePrompt = "Which treatment zone should I use for these product changes?";
    public const string ZoneChangeZoneResume = @"^(?:for those product changes|für diese produktänderungen)[,:\s]+"
        + @"(?:use (?:the )?(?:zone|area)|verwende (?:die )?(?:zone|fläche))\s+(?<zone>[^?;\r\n]{1,100}?)[.!]?\s*$";
    public const string ZoneChangeZoneAnswer = @"^(?!(?:add|remove|use|show|open|create|read|explain|what|how|why|füge|entferne|zeige|öffne|welche|was|wie|warum)\b)[^?;:\r\n]{1,100}$";
}
