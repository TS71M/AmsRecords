using System.Globalization;
using System.Text.RegularExpressions;
using AmsRecords.Assistant;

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
    public static string MonthlyNitrogenQuestion { get; } = @"^(?:(?:please|bitte)\s+)?(?:compare monthly (?:nitrogen|N) in (?:this|the) alternative"
        + @"|vergleiche (?:die )?monatliche(?:n)? stickstoffmengen? in (?:dieser|der) alternative"
        + @"|(?:compare (?:nitrogen|N) in|vergleiche stickstoff im)\s+(?<month>" + AssistantCalendarDates.MonthNames
        + @")(?:\s+(?<year>[0-9]{4}))?\s+(?:(?:for|in) (?:this|the)|in (?:dieser|der)) alternative)[.!?]?$";
    public const string MonthlyNitrogenPreviewRequired = "Preview the alternative to compare monthly nitrogen.";
    public const string MonthlyNitrogenMonthUnavailable = "That month is outside the preview’s planning year.";

    public static string? ReadMonthlyNitrogenQuestion(string question)
    {
        var match = Regex.Match(question.Trim(), MonthlyNitrogenQuestion, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? string.Join(" ", new[] { match.Groups["month"].Value.ToLowerInvariant(), match.Groups["year"].Value }
            .Where(value => value.Length > 0)) : null;
    }

    public static IReadOnlyDictionary<string, string>? DescribeMonthlyNitrogen(PlannerNitrogenAlternativePreviewDto preview, Func<string, string> translate)
    {
        if (preview.MonthlyNitrogen is not { Count: 12 } months || preview.Options.FindCheaper && preview.CostComparison?.Result.Schedule is null)
            return null;

        var culture = CultureInfo.CurrentCulture;
        var title = translate("Planned nitrogen for the reviewed programme, in g N/m².");
        string ApplicationDays(int count) => count == 1 ? translate("1 application day")
            : string.Format(culture, translate("{0} application days"), count);
        var answers = new Dictionary<string, string>();
        var lines = new List<string> { title };
        foreach (var month in months.OrderBy(item => item.Month))
        {
            var line = string.Format(culture,
                translate("{0}. Original {1:0.############} on {2}. Alternative {3:0.############} on {4}. Change {5:+0.############;-0.############;0}. Captured GP {6:0.######}%."),
                month.Month.ToString("Y", culture), month.SourceGramsPerM2, ApplicationDays(month.SourceApplicationDays), month.ProposedGramsPerM2,
                ApplicationDays(month.ProposedApplicationDays), month.ProposedGramsPerM2 - month.SourceGramsPerM2, month.GrowthPotentialPercent);
            lines.Add(line);
            foreach (var name in AssistantCalendarDates.NamesForMonth(month.Month.Month))
            {
                answers[name] = title + "\n" + line;
                answers[FormattableString.Invariant($"{name} {month.Month.Year:0000}")] = title + "\n" + line;
            }
        }
        answers[""] = string.Join("\n", lines);
        return answers;
    }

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
