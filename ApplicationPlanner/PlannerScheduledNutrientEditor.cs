using System.Globalization;
using System.Text.RegularExpressions;
using Lib.Planning;

namespace AmsRecords.ApplicationPlanner;

public sealed record PlannerScheduledNutrientEditor(string Page, Dictionary<string, string?> RouteValues, string? Fragment)
{
    public const string DensityInstructionPattern =
        @"^\s*(?:(?:please|bitte)[ ,]+)?(?:set|change|update|setze|ändere|aktualisiere)\s+(?:(?:the|die)\s+)?"
        + @"(?:(?:frozen|captured|erfasste|eingefrorene)\s+)?(?<quantity>density|dichte)\s+(?:for|of|für|von)\s+"
        + @"(?:(?:the\s+frozen\s+product|das\s+eingefrorene\s+produkt)\s+)?(?<product>[^\r\n;?]{1,250}?)"
        + @"\s+(?:to|auf)\s+(?<value>[^\r\n;?]{1,100}?)\s*[.!]?\s*$";

    public const string DensityFollowUpPattern = @"^[ \t]*(?:(?<reference>for\s+that\s+scheduled\s+nutrient\s+review|zu\s+dieser\s+nährstoffprüfung)[ \t]*[:,][ \t]*)?"
        + @"(?:(?:set\s+(?:that|this)\s+|setze\s+diese\s+)(?<quantity>density|dichte)\s+(?:to|auf)\s+|(?<quantity>density|dichte)[ \t]*:[ \t]*)"
        + @"(?<value>[^\r\n;?]{1,100}?)[ \t]*[.!]?[ \t]*$";

    public static readonly string DensityFollowUpBrowserPattern = Regex.Replace(DensityFollowUpPattern, @"\(\?<\w+>", "(?:");
    static readonly Regex DensityFollowUp = new(DensityFollowUpPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static Match MatchDensityFollowUp(string question) => question.Length <= 200
        && !PlannerAlternativeScheduleCommand.ReferencesAttachment(question) ? DensityFollowUp.Match(question) : Match.Empty;

    public const string RateUnitInstructionPattern =
        @"^\s*(?:(?:please|bitte)[ ,]+)?(?:set|change|update|setze|ändere|aktualisiere)\s+(?:(?:the|die)\s+)?"
        + @"(?:rate\s+unit|application\s+unit|aufwandmengeneinheit)\s+(?:for|of|für|von|des)\s+(?:(?:the|das|dem)\s+)?"
        + @"(?:(?:frozen|captured)\s+product\s+|(?:eingefroren\w*|erfasst\w*)\s+produkt\w*\s+)?(?<product>[^\r\n;?]{1,250}?)"
        + @"(?:\s+(?:from|von)\s+(?<sourceUnit>[^\r\n;?]{1,60}?))?(?:\s+(?:to|auf)(?:\s+(?<value>[^\r\n;?]{1,100}?))?)?\s*[.!]?\s*$";

    public const string RateUnitPrompt = "Which application rate unit should I use for this captured product? For example, kg/ha.";
    public const string RateUnitReplyPrefix = @"^\s*(?:rate\s+unit|aufwandmengeneinheit)\s*:\s*";
    public const string ShortRateUnitReply = @"^\s*(?=[^\r\n]*(?:/|\b(?:per|pro|je)\b))(?<unit>[\p{L}\p{N}][\p{L}\p{N} /.^²³-]{0,60}?)\s*[.!]?\s*$";

    public static readonly Regex RateUnitInstruction = new(RateUnitInstructionPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static FertilizerApplicationRateUnit? ReadExactRateUnit(string value)
    {
        var units = FertilizerRateDefinitions.All.Where(definition => Regex.IsMatch(value.Trim(),
            @"\A" + RateUnitPattern(definition.Unit) + @"\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).Take(2).ToArray();
        return units is [var match] ? match.Unit : null;
    }

    public static string RateUnitPattern(FertilizerApplicationRateUnit unit)
    {
        var label = FertilizerRateDefinitions.Get(unit).Label;
        var shortLabel = string.Join(@"\s*/\s*", label.Split('/').Select(Regex.Escape))
            .Replace("²", @"(?:²|\^?2)", StringComparison.Ordinal);
        var longLabel = unit switch
        {
            FertilizerApplicationRateUnit.KilogramsPerHectare => @"(?:kilograms?|kilogramm)\s+(?:per|pro|je)\s+(?:hectares?|hektar)",
            FertilizerApplicationRateUnit.LitresPerHectare => @"lit(?:res?|ers?)\s+(?:per|pro)\s+(?:hectares?|hektar)",
            FertilizerApplicationRateUnit.GramsPerSquareMetre => @"grams?\s+(?:per|pro)\s+(?:square\s+met(?:res?|ers?)|quadratmeter)",
            FertilizerApplicationRateUnit.MillilitresPerSquareMetre => @"millilit(?:res?|ers?)\s+(?:per|pro)\s+(?:square\s+met(?:res?|ers?)|quadratmeter)",
            _ => Regex.Escape(label)
        };
        return @"(?<![\p{L}])(?:" + shortLabel + "|" + longLabel + @")(?![\p{L}\p{N}])";
    }

    public const string AddNutrientInstructionPattern =
        @"^\s*(?:(?:please|bitte)[ ,]+)?(?:add\s+(?:the\s+)?nutrient|ergänze\s+(?:den\s+)?nährstoff)\s+"
        + @"(?<name>[\p{L}][\p{L}\p{M}\p{N} .+\-]{0,119}?)(?:(?:\s*\(|\s*,?\s+(?:code|kürzel)\s*:?\s+)"
        + @"(?<code>[\p{L}\p{N}][\p{L}\p{N}+\-]{0,19})\)?\s*,?)?\s+"
        + @"(?:to\s+(?:the\s+)?(?:frozen|captured)\s+product|im\s+(?:eingefrorenen|erfassten)\s+produkt)\s+"
        + @"(?<product>[^\r\n;?]{1,250}?)(?:\s+(?:at|mit)\s+(?<declaration>(?:[^\r\n;,?]|,(?=\d)){1,100}))?"
        + @"(?:,\s*(?:source|quelle)\s+(?<source>[^\r\n;?]{1,250}))?\s*[.!]?\s*$";

    public const string CorrectNutrientInstructionPattern =
        @"^\s*(?:(?:please|bitte)[ ,]+)?(?:set|change|correct|mark|setze|ändere|korrigiere|markiere)\s+(?:(?:the|den)\s+)?"
        + @"(?:nutrient(?:\s+code)?|nährstoff(?:(?:\s+mit)?\s+kürzel)?)\s+(?<code>[\p{L}\p{N}][\p{L}\p{N}+\-]{0,19})\s+"
        + @"(?:for|in|of|für|im)\s+(?:(?:(?:the|das)\s+)?(?:(?:frozen|captured)\s+product|(?:eingefroren\w*|erfasst\w*)\s+produkt)\s+)?"
        + @"(?<product>[^\r\n;?]{1,250}?)\s+(?:(?:to|auf)\s+(?<declaration>[^\r\n;?]{1,100}?)"
        + @"(?:\s*,?\s+(?<verifyAfterAmount>and\s+mark\s+(?:it\s+)?as\s+verified"
        + @"|und\s+markiere\s+(?:(?:ihn|es)\s+)?als\s+(?:geprüft|verifiziert|bestätigt)))?"
        + @"|(?<verified>as\s+verified|als\s+(?:geprüft|verifiziert|bestätigt)))\s*[.!]?\s*$";

    public static PlannerScheduledNutrientEditor? For(PlannerSeasonScopeDto scope, PlannerSeasonAreaNutrientsDto area,
        PlannerSeasonNutrientIssueDto issue, string returnUrl)
    {
        if (issue.ProductSnapshotPubId is not Guid product || product == Guid.Empty
            || issue.Kind == PlannerSeasonNutrientIssueKind.MissingProduct)
            return null;

        var routes = new Dictionary<string, string?> {
            ["fieldPubId"] = scope.FieldPubId.ToString(), ["year"] = scope.Year.ToString(CultureInfo.InvariantCulture),
            ["planPubId"] = scope.PlanPubId.ToString(), ["revisionPubId"] = scope.RevisionPubId.ToString(),
            ["returnUrl"] = returnUrl
        };
        if (issue.Kind == PlannerSeasonNutrientIssueKind.Schedule)
        {
            if (area.PubId == Guid.Empty || issue.Month is < 1 or > 12) return null;
            routes["productSnapshotPubId"] = product.ToString();
            routes[area.LinkedZones is { Count: > 0 } ? "groupPubId" : "zonePubId"] = area.PubId.ToString();
            routes["month"] = issue.Month.ToString(CultureInfo.InvariantCulture);
            return new("Weeks", routes, null);
        }

        routes["settingsTask"] = "inputs";
        routes["snapshotSelection"] = $"product:{product:D}";
        var fragment = issue.Kind switch
        {
            PlannerSeasonNutrientIssueKind.MissingDensity => "ProductInput_DensityKgPerL",
            PlannerSeasonNutrientIssueKind.MissingRateUnit => "ProductInput_RateUnit",
            _ => "frozenProductFormulation"
        };
        return new("Plans", routes, fragment);
    }
}
