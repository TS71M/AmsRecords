using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.ApplicationPlanner;

public static class AssistantPlanProductAdditionCommand
{
    public const string StockUnitPrompt = "Is that a quantity or a pack count? Reply with a unit like kg, or with a pack type like bags or containers of 5 L.";
    public const string StockBalancePrompt = "Give one exact stock balance with its unit. Reply for example with Stock balance: 25 kg.";
    public const string StockPackSizePrompt = "What is the size of each pack? Reply for example with Pack size: 20 kg.";
    public const string OpenStockPrompt = "Is the amount left in each open pack or in total? Reply “each” or “in total”.";
    public const string CaptureOpenStockPrompt = "For the selected product, is the amount left in each open pack or in total? Reply “each” or “in total”.";
    const string OpenBasis = @"(?<each>each|per pack|apiece|jeweils|pro gebinde|je|por envase|por embalagem|par emballage)|(?<total>total|in total|altogether|insgesamt|zusammen|en total|no total|au total)";
    public static bool? IsPerPack(string answer)
    {
        var match = Regex.Match(answer.Trim(), "^(?:" + OpenBasis + @")[.!]?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? match.Groups["each"].Success : null;
    }
    public const string StockMixedPacksPrompt = "Give a count and compatible size for each group of packs, or give the total stock balance and unit.";
    public const string StockReviewPrepared = "Review the selected product and prefilled stock balance, then preview and confirm the addition.";
    public const string StockBalanceReply = @"^(?:stock balance|lagerbestand)\s*:\s*(?<balance>[^?!;\r\n]{1,120}?)[.!]?\s*$";
    public const string StockPackSizeReply = @"^(?:pack size|gebindegröße)\s*:\s*(?<size>[^?!;\r\n]{1,100}?)[.!]?\s*$";
    const string PackageUnitPattern = @"(?:bags?|containers?|packs?|packages?|bottles?|jugs?|canisters?|drums?|pails?|buckets?|cartons?|tubs?|sacks?|sack|säcken?|gebinden?|kanistern?|flaschen?|behältern?|kartons?|fass|fässern?|eimern?)";
    const string HalfFullPackage = @"(?:half[-– \t]+full|halb[ \t]*volle[nr]?)";
    const string FullPackage = @"(?:full|unopened|volle[nr]?|ungeöffnete[nr]?)";
    const string PackSizeConnector = @"(?:of|with|at|each|à|zu|mit|je|jeweils)";
    public const string StockUnitReply = @"^(?:(?<explicit>stock unit|lagereinheit)\s*:\s*)?(?<unit>(?<sized>"
        + PackageUnitPattern + @"\s+" + PackSizeConnector + @"\s+[^?!;\r\n]{1,80}?)|[\p{L}][\p{L} ()]{0,23})[.!]?\s*$";
    static readonly Regex UnitReply = new(StockUnitReply,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    const string PerPack = @"(?:each|apiece|jeweils|(?:per|pro|a)\s+" + PackageUnitPattern + ")";
    const string NumericPackSize = @"[0-9]+(?:[.,][0-9]+)?";
    const string SpokenPackSize = "(?:" + AssistantSpokenNumbers.DecimalPhrasePattern
        + "|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    public const string ShortStockPackSizeReply = @"^(?:(?:each\s+" + PackageUnitPattern + @"\s+(?:weighs|holds|contains|is)"
        + @"|they\s+(?:weigh|hold|contain|are)"
        + @"|they['’]re"
        + @"|(?:jeder|jede|jedes)\s+" + PackageUnitPattern + @"\s+(?:wiegt|fasst|enthält|hat)"
        + @"|sie\s+(?:wiegen|fassen|enthalten|haben))\s+)?"
        + @"(?<size>(?:" + NumericPackSize + @"\s*|" + SpokenPackSize
        + @"\s+)[\p{L}][\p{L} ()]{0,23}?)(?:\s+(?:" + PerPack + @"|in\s+each\s+" + PackageUnitPattern
        + @"))?[.!]?\s*$|^(?:" + OpenBasis + @")[.!]?$";
    const string WholePackageCount = @"(?:[0-9]{1,9}|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    const string AdditionalHalfPack = @"[ \t]+(?:and[ \t]+(?:a|one)[ \t]+half|und[ \t]+(?:ein[ \t]+)?halb)";
    const string SpokenPackageDecimal = WholePackageCount + @"[ \t]+(?:point|komma)[ \t]+(?:" + AssistantSpokenNumbers.DigitPattern
        + @")(?:[ \t]+(?:" + AssistantSpokenNumbers.DigitPattern + @")){0,2}(?![\p{L}\d])";
    const string PackageCount = "(?:" + SpokenPackageDecimal + "|" + WholePackageCount + AdditionalHalfPack
        + @"|[0-9]{1,9}(?:[.,][0-9]{1,3})?|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    static readonly Regex TrailingHalfPack = new(AdditionalHalfPack + @"\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    const string HalfPackageCount = @"(?:half\s+(?:a|an)|(?:ein\s+halbe[rs]|eine\s+halbe|einen\s+halben))";
    const string PackMultiplier = @"(?:[ \t]*[x×][ \t]*|\s+(?:times|mal)\s+)";
    const string PackageStockBody = "(?<count>(?<half>" + HalfPackageCount + ")|" + PackageCount
        + @")(?:\s+(?:(?<sizeBefore>" + NumericPackSize + "|" + SpokenPackSize
        + @")[ \t-]*(?<unitBefore>(?:(?!\b(?:per|pro)\b)[\p{L} ]){1,24}?)[ \t-]+)?"
        + @"(?:(?:" + FullPackage + "|(?<halfFull>" + HalfFullPackage + @"))\s+)?(?<package>" + PackageUnitPattern + @")(?:(?:\s+" + PackSizeConnector + @"\s+(?:(?:je|jeweils)\s+)?|,\s*|\s+(?=\d|" + SpokenPackSize + @"\b))"
        + @"(?:(?:each\s+)?(?:weighing|holding|containing|weighs|holds|contains)\s+)?(?<sizeAfter>[^?!;\r\n]+?)"
        + @"(?:\s+" + PerPack + @")?,?)?"
        + "|" + PackMultiplier + @"(?<multiplierSize>[^?!;\r\n]+?)(?:\s+(?<package>"
        + PackageUnitPattern + @"))?)";
    public const string PackageStockPattern = "^" + PackageStockList + @"[.!]?\s*$";
    static readonly Regex PackageStock = new("^" + PackageStockBody + @"[.!]?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    const string EnglishStockLocation = @"(?:in\s+stock|of\s+stock|on\s+hand)";
    public const string PackageStockPhrasingPattern =
        @"^(?:(?:i|we)\s+have|(?:i|we)['’]ve\s+got|there\s+(?:is|are)|ich\s+habe|wir\s+haben)\s+|"
        + @"\s+(?:" + EnglishStockLocation + @"|auf\s+lager)[.!]?$";
    static readonly Regex PackageStockPhrasing = new(PackageStockPhrasingPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    const string MeasuredStockQuantity = "(?:" + NumericPackSize + "|" + SpokenPackSize + @")[ \t]*[\p{L}][\p{L} .()]{0,23}?";
    const string OpenPackRemainderLead = @"(?:(?:one|an?|1)\s+(?:open|opened)\s+" + PackageUnitPattern + @"\s+(?:with|containing)"
        + @"|(?:ein(?:e[mnrs]?)?|1)\s+(?:offen|geöffnet)e[mnrs]?\s+" + PackageUnitPattern + @"\s+mit)\s+";
    const string OpenGroupLead = @"(?:open|opened|offene|geöffnete|angebrochene)\s+";
    const string OpenGroupAmount = @"(?<openCount>" + WholePackageCount + @")\s+" + OpenGroupLead
        + "(?<openUnit>" + PackageUnitPattern + @")\s+(?:with|containing|mit)\s+"
        + @"(?:(?<beforeBasis>each|je|jeweils|insgesamt|zusammen)\s+)?(?<openAmount>" + MeasuredStockQuantity + ")"
        + @"(?:\s+(?:left|remaining|rest))?(?:\s+(?<afterBasis>each|apiece|in total|altogether|insgesamt|zusammen))?";
    const string LooseStockBody = "(?:" + OpenGroupAmount + "|(?<quantity>" + MeasuredStockQuantity + @")\s+(?:loose|lose|unverpackt"
        + @"|left\s+in\s+an?\s+open\s+" + PackageUnitPattern + ")|" + OpenPackRemainderLead + "(?<remainder>"
        + MeasuredStockQuantity + @")(?:\s+(?:left|remaining|rest))?)";
    static readonly Regex LooseStock = new("^" + LooseStockBody + @"[.!]?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    const string PackageGroupSeparator = @"(?:\s*,?\s+(?:and|und)\s+|\s*\+\s*|,\s+(?=" + OpenPackRemainderLead + "|"
        + "(?:" + PackageCount + "|" + HalfPackageCount + @")\s+(?:(?:" + FullPackage + "|" + HalfFullPackage + @")\s+|" + OpenGroupLead + ")?" + PackageUnitPattern + @"\b)"
        + @"|,\s*(?=" + PackageCount + PackMultiplier + "(?:" + NumericPackSize + "|" + SpokenPackSize + ")))";
    static readonly Regex PackageGroupBreak = new(PackageGroupSeparator,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    // The browser uses this pattern to route the request; the server parses and checks each group.
    const string PackageStockList = "(?:" + LooseStockBody + "|" + PackageStockBody + ")"
        + "(?:" + PackageGroupSeparator + @"[^?!;\r\n]{1,120}?){0,3}";

    public static bool IsPackageUnit(string value) => Regex.IsMatch(value.Trim(), @"\A" + PackageUnitPattern + @"\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool IsSizedPackageUnit(string value) => UnitReply.Match(value.Trim()).Groups["sized"].Success;

    public static bool MatchesPackSizePrompt(string? answer, string prompt, string? openPrompt = null)
        => answer == prompt || answer?.StartsWith(prompt + "\n", StringComparison.Ordinal) == true
            || openPrompt is not null && answer?.StartsWith(openPrompt + "\n", StringComparison.Ordinal) == true;

    public static StockGroup? ReadPackageStock(string stated)
        => ReadStockGroup(PackageStockPhrasing.Replace(stated.Trim(), ""));

    public static bool IsPackageStock(string stated)
        => ReadPackageStock(stated) is not null || ReadPackageStockMix(stated) is not null;

    public sealed record StockGroup(string Count, string? Package, string? Size, bool IsHalfPack = false, string? HalfFullQualifier = null)
    {
        public string? OpenStatement { get; init; }
        public bool NeedsOpenBasis => OpenStatement is not null;
        public string CountAndPackage => HalfFullQualifier is null ? $"{Count} {Package}" : $"{Count} {HalfFullQualifier} {Package}";
    }

    public static decimal? ReadPackageCount(StockGroup group)
    {
        decimal? countValue = 0.5m;
        if (!group.IsHalfPack)
        {
            var half = TrailingHalfPack.Match(group.Count);
            var count = half.Success ? group.Count[..half.Index] : AssistantSpokenNumbers.NormalizeDecimals(group.Count);
            countValue = decimal.TryParse(count.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var numeric)
                ? numeric : AssistantSpokenNumbers.ReadCardinalPhrase(count);
            if (half.Success) countValue += 0.5m;
        }
        return group.HalfFullQualifier is null ? countValue : countValue / 2m;
    }

    public static IReadOnlyList<StockGroup>? ReadPackageStockMix(string stated)
    {
        var text = PackageStockPhrasing.Replace(stated.Trim(), "");
        List<StockGroup> groups = [];
        var start = 0;
        foreach (Match separator in PackageGroupBreak.Matches(text))
        {
            if (ReadStockGroup(text[start..separator.Index].Trim()) is not { } group) continue;
            groups.Add(group);
            start = separator.Index + separator.Length;
        }
        if (groups.Count is < 1 or > 3 || ReadStockGroup(text[start..].Trim()) is not { } last) return null;
        groups.Add(last);
        return groups.Any(group => group.Package is not null) ? groups : null;
    }

    static StockGroup? ReadStockGroup(string stated)
    {
        var loose = LooseStock.Match(stated);
        if (loose.Groups["openCount"] is { Success: true } count)
        {
            var group = new StockGroup(count.Value, loose.Groups["openUnit"].Value, loose.Groups["openAmount"].Value);
            var before = loose.Groups["beforeBasis"];
            var after = loose.Groups["afterBasis"];
            var packs = ReadPackageCount(group);
            if (packs is not > 0 || before.Success && after.Success) return null;
            if (!before.Success && !after.Success)
                return packs == 1 ? new("1", null, group.Size) : group with { OpenStatement = stated.TrimEnd('.', '!').Trim() };
            return (before.Success ? before : after).Value.ToLowerInvariant() switch
            {
                "each" or "apiece" or "je" or "jeweils" => group,
                _ => new("1", null, group.Size)
            };
        }
        return loose.Success
            ? new("1", null, loose.Groups["remainder"].Success ? loose.Groups["remainder"].Value : loose.Groups["quantity"].Value)
            : ReadPackageStockBody(stated);
    }

    static StockGroup? ReadPackageStockBody(string stated)
    {
        var match = PackageStock.Match(stated);
        if (!match.Success || match.Groups["sizeBefore"].Success && match.Groups["sizeAfter"].Success) return null;
        var size = match.Groups["sizeBefore"].Success
            ? $"{match.Groups["sizeBefore"].Value} {match.Groups["unitBefore"].Value.Trim()}"
            : match.Groups["sizeAfter"] is { Success: true } suffix ? suffix.Value
            : match.Groups["multiplierSize"] is { Success: true } multiplier ? multiplier.Value : null;
        var package = match.Groups["package"];
        var halfFull = match.Groups["halfFull"] is { Success: true } qualifier ? qualifier.Value : null;
        return new(match.Groups["count"].Value, package.Success ? package.Value : "packs", size, match.Groups["half"].Success, halfFull);
    }

    public static string? ReadPackageStockReply(string question)
    {
        if (question.Length > 150) return null;
        var stock = PackageStockPhrasing.Replace(question.Trim(), "");
        return ReadStockGroup(stock) is not null || ReadPackageStockMix(stock) is not null ? stock : null;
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
            if (shortSize.Success) return (shortSize.Groups["size"].Success ? shortSize.Groups["size"].Value.Trim() : question.Trim(), false, false, true);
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

    public const string StockSuffix = @"\b(?:with|mit)\s+(?:[^?!;\r\n]{1,120}?\s+(?:" + EnglishStockLocation + @"|auf\s+lager)|"
        + PackageStockList + @")[.!]?\s*$";
    const string StockAddition = @"^(?:(?:please\s+)?add\s+(?:product\s+)?" + ProductNamePattern + @"(?:\s+to\s+" + PlanTarget + @")?"
        + @"\s+with\s+(?<stock>[^?!;\r\n]{1,120}?)\s+" + EnglishStockLocation + @"|(?:bitte\s+)?füge\s+(?:das\s+produkt\s+)?"
        + ProductNamePattern + @"(?:\s+zum\s+(?:dünge)?plan)?\s+hinzu\s*,?\s+mit\s+(?<stock>[^?!;\r\n]{1,120}?)\s+auf\s+lager)[.!]?\s*$";
    const string ShortPackageAddition = @"^(?:(?:please\s+)?add\s+(?:product\s+)?" + ProductNamePattern + @"(?:\s+to\s+" + PlanTarget + @")?\s+with"
        + @"|(?:bitte\s+)?füge\s+(?:das\s+produkt\s+)?" + ProductNamePattern + @"(?:\s+zum\s+(?:dünge)?plan)?\s+hinzu\s*,?\s+mit)"
        + @"\s+(?<stock>" + PackageStockList + @")[.!]?\s*$";
    public const string PackQualifiedAddition = @"^(?:(?:please\s+)?add\s+(?:product\s+)?" + ProductNamePattern
        + @"\s+in\s+(?<pack>[^?!;\r\n]{1,60}?)\s+" + PackageUnitPattern + @"\s+to\s+" + PlanTarget
        + @"(?:\s+with\s+(?<stock>[^?!;\r\n]{1,120}?)\s+" + EnglishStockLocation + @")?|(?:bitte\s+)?füge\s+(?:das\s+produkt\s+)?" + ProductNamePattern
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
