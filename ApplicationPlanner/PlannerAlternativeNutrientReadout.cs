using System.Globalization;
using System.Text.RegularExpressions;

namespace AmsRecords.ApplicationPlanner;

public static class PlannerAlternativeNutrientReadout
{
    public static string Question { get; } = @"^(?:(?:please|bitte)\s+)?(?:compare (?:the )?nutrients in (?:this|the) alternative"
        + @"|how (?:do|would) (?:the )?nutrient totals change in (?:this|the) alternative"
        + @"|what nutrients change in (?:this|the) alternative"
        + @"|vergleiche (?:die )?nährstoffe in (?:dieser|der) alternative|welche nährstoffmengen ändern sich in (?:dieser|der) alternative"
        + @"|(?:compare (?:the )?|vergleiche )(?<nutrient>"
        + string.Join('|', PlannerNutrientNames.Codes.SelectMany(PlannerNutrientNames.Terms).Distinct()
            .OrderByDescending(term => term.Length).Select(term => Regex.Escape(term).Replace(@"\ ", @"\s+")))
        + @") in (?:this|the|dieser|der) alternative)[.!?]?$";
    public const string PreviewRequired = "Preview the alternative to compare its nutrient totals.";
    public const string Empty = "The preview has no comparable nutrient totals.";
    public const string NoMatch = "The preview has no captured total for that nutrient.";
    public const string NutrientLine = "{0} in g/m². Original {1}. Alternative {2}. Change {3}.";

    public static string? ReadQuestion(string question)
    {
        var match = Regex.Match(question.Trim(), Question, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? Regex.Replace(match.Groups["nutrient"].Value.ToLowerInvariant(), @"\s+", " ") : null;
    }

    public static string Describe(PlannerNitrogenAlternativePreviewDto preview, Func<string, string> translate, string? nutrient = null)
    {
        if (!HasTotals(preview)) return translate(Empty);
        var rows = string.IsNullOrEmpty(nutrient) ? preview.Nutrients
            : preview.Nutrients.Where(row => PlannerNutrientNames.Terms(row.Code).Contains(nutrient, StringComparer.Ordinal)).ToArray();
        return rows.Count > 0 ? Format(rows, translate) : translate(NoMatch);
    }

    public static IReadOnlyDictionary<string, string> DescribeByNutrient(PlannerNitrogenAlternativePreviewDto preview, Func<string, string> translate)
        => HasTotals(preview) ? preview.Nutrients.SelectMany(row => PlannerNutrientNames.Terms(row.Code).Distinct().Select(term => (Term: term, Row: row)))
            .GroupBy(entry => entry.Term).ToDictionary(group => group.Key, group => Format(group.Select(entry => entry.Row), translate))
            : new Dictionary<string, string>();

    static bool HasTotals(PlannerNitrogenAlternativePreviewDto preview)
        => preview.Nutrients.Count > 0 && (!preview.Options.FindCheaper || preview.CostComparison?.Result.Proposed is not null);

    static string Format(IEnumerable<PlannerNitrogenAlternativeNutrientDto> nutrients, Func<string, string> translate)
    {
        var culture = CultureInfo.CurrentCulture;
        string Amount(decimal? value, bool signed = false) => value is { } available
            ? available.ToString(signed ? "+0.############;-0.############;0" : "0.############", culture)
            : translate("Unknown");
        var rows = nutrients.Select(nutrient => string.Format(culture, translate(NutrientLine), nutrient.Code,
            Amount(nutrient.SourceGramsPerM2), Amount(nutrient.ProposedGramsPerM2),
            Amount(nutrient.ProposedGramsPerM2 - nutrient.SourceGramsPerM2, signed: true)));
        return string.Join("\n", rows);
    }
}
