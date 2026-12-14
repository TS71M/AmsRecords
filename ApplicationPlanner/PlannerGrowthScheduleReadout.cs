using System.Globalization;
using System.Text.RegularExpressions;
using AmsRecords.Assistant;

namespace AmsRecords.ApplicationPlanner;

public sealed record PlannerGrowthScheduleMonth(DateOnly Month, decimal GrowthPotentialPercent, int Applications,
    decimal RequestedNitrogen, decimal DeliveredNitrogen);
public sealed record PlannerGrowthApplicationDate(string Pattern, string Answer);

public enum PlannerGrowthReadout { MonthlyTotals, Schedule, DatesBelowCutoff, ApplicationDate, NamedMonth, FixedDates }

public static class PlannerGrowthScheduleReadout
{
    public const string MonthlyQuestion = @"^(?:(?:please|bitte)\s+)?(?:how much (?:nitrogen|N) (?:does|will|would) (?:this|the) (?:programme|program|schedule|alternative) (?:deliver|apply) (?:each|per) month"
        + @"|how many (?:applications|doses) (?:are (?:planned|scheduled) )?(?:each|per) month"
        + @"|(?:what are|show(?: me)?) (?:the )?monthly nitrogen (?:delivery|totals?)"
        + @"|why (?:does|can) (?:a|the) month (?:deliver more nitrogen than|exceed) (?:the )?four[- ]week (?:nitrogen )?reference"
        + @"|wie viel stickstoff (?:liefert|bringt) (?:(?:dieses|das) (?:programm|düngeprogramm)|(?:diese|die) alternative) (?:pro|je) monat(?: aus)?"
        + @"|wie viele (?:anwendungen|gaben) (?:sind )?(?:pro|je) monat(?: geplant)?"
        + @"|warum (?:kann|darf) ein monat (?:die )?vier[- ]wochen[- ]referenz überschreiten"
        + @"|zeig(?:e)? (?:mir )?(?:die )?monatlichen stickstoffmengen)[.!?]?$";

    public const string PreviewRequired = "Preview applications to see the current monthly nitrogen totals.";
    public const string MonthAnswer = "{0}. Planned application count is {1}. Requested nitrogen is {2}. The proposed rates deliver {3}.";
    public const string MonthGrowthAnswer = "Growth potential is {0}%.";
    public const string MonthlyFourWeekBasis = "At 100% growth potential, {0} per application corresponds to {1} over four weeks. The interval continues across month boundaries, so an extra application date keeps its dose.";
    public const string MonthlyAnnualBasis = "The full-growth dose of {0} per application uses the original annual nitrogen total as its reference.";
    public const string ScheduleQuestion = @"^(?:(?:please|bitte)\s+)?(?:what changes in this (?:preview|programme|program|schedule)|(?:explain|summarize|summarise) this (?:application )?(?:schedule|preview)"
        + @"|what is (?:the|our) (?:four[- ]week )?(?:nitrogen reference|nitrogen basis)(?: (?:for|in) (?:this|the) (?:programme|program|alternative))?"
        + @"|what nitrogen (?:reference|basis) is (?:this|the) (?:programme|program|alternative) using"
        + @"|what (?:four[- ]week (?:nitrogen )?reference|nitrogen (?:reference|basis)) (?:are we keeping|does (?:this|the) (?:programme|program|alternative) use)"
        + @"|how many (?:applications|doses) (?:will|would) (?:this|the) (?:programme|program|schedule|alternative) (?:make|apply|create)"
        + @"|how many (?:applications|(?:application )?dates) (?:are|were|will be) (?:skipped )?below (?:the )?(?:GP )?cutoff"
        + @"|was ändert sich in dieser vorschau|erkläre (?:mir )?(?:diesen zeitplan|diese vorschau)"
        + @"|welche (?:vier[- ]wochen[- ]referenz|stickstoffreferenz) (?:gilt|verwenden wir|verwendet (?:dieses programm|diese alternative))"
        + @"|wie viele (?:anwendungen|termine) liegen unter (?:der|dem) (?:GP[- ]?)?(?:schwelle|grenzwert))[.!?]?$";
    public const string CutoffDatesQuestion = @"^(?:(?:please|bitte)\s+)?(?:which (?:application )?dates (?:are|were|will be) (?:skipped )?below (?:the )?(?:(?:GP|growth[- ]potential) )?cutoff"
        + @"|(?:list|show(?: me)?) (?:the )?(?:application )?dates below (?:the )?(?:(?:GP|growth[- ]potential) )?cutoff"
        + @"|welche (?:anwendungen|termine) liegen unter (?:der|dem) (?:GP[- ]?)?(?:schwelle|grenzwert))[.!?]?$";
    public const string SchedulePreviewRequired = "Preview applications to check the current schedule.";
    public const string FixedDatesQuestion = @"^(?:(?:please|bitte)\s+)?(?:when are (?:the )?applications (?:planned|scheduled)|what are (?:the )?(?:planned )?application dates"
        + @"|(?:what|which) dates (?:are|will be) (?:planned|scheduled)|(?:list|read(?: me)?|show(?: me)?) (?:the )?(?:seasonal |planned )?(?:application )?dates"
        + @"|wann (?:sind|finden) (?:die )?anwendungen (?:geplant|statt)|welche anwendungstermine sind geplant|(?:lies|zeige) (?:mir )?(?:die )?anwendungstermine(?: vor)?)[.!?]?$";
    public const string FixedDatesSummary = "The seasonal preview has {0} application dates.";
    public const string EarlierMidpointAnswer = "The middle application uses {0}, the earlier of the two dates nearest the midpoint.";
    public static string NamedMonthQuestion { get; } =
        @"^(?:(?:please|bitte)\s+)?(?:how much (?:nitrogen|N) (?:does|will|would) (?:this|the) (?:programme|program|schedule|alternative) (?:deliver|apply) in"
        + @"|how many (?:applications|doses) (?:are (?:planned|scheduled)|will there be) in|(?:show me|what is) (?:the )?nitrogen (?:delivery|total) for"
        + @"|wie viel stickstoff (?:liefert|bringt) (?:(?:dieses|das) (?:programm|düngeprogramm)|(?:diese|die) alternative) im"
        + @"|wie viele (?:anwendungen|gaben) sind im)\s+(?<month>" + AssistantCalendarDates.MonthNames
        + @")(?:\s+(?<year>[0-9]{4}))?(?:\s+(?:geplant|vorgesehen))?[.!?]?$";
    public const string NamedMonthUnavailable = "The current preview has no application dates in that month.";
    static string ApplicationDateLiteral { get; } = @"(?:[0-9]{4}-[0-9]{2}-[0-9]{2}|[0-9]{1,2}\.[0-9]{1,2}\.[0-9]{4}|"
        + AssistantCalendarDates.NamedDayMonthPattern + @"(?:(?:\s*,\s*|\s+)[0-9]{4})?)";
    public static string ApplicationDateQuestion { get; } =
        @"^(?:(?:please|bitte)\s+)?(?:(?:why (?:is|was) (?:the )?application (?:on )?|why (?:is|was) )(?<date>" + ApplicationDateLiteral + @") (?:skipped|omitted)"
        + @"|(?:what (?:is planned|happens) on|explain the application on|was ist am) (?<date2>" + ApplicationDateLiteral + @")(?: geplant)?"
        + @"|warum (?:wird|wurde) (?:der termin am )?(?<date3>" + ApplicationDateLiteral + @") ausgelassen)[.!?]?$";
    public const string ApplicationDateUnavailable = "No application date in this preview matches that date.";
    public const string ScheduleDatesAnswer = "The {1}-day schedule plans applications on {2} of the {0} dates in the preview.";
    public const string ScheduleCutoffAnswer = "The cutoff is {1}% growth potential. The count below it is {0}.";
    public const string ScheduleOtherZeroAnswer = "The count at or above the cutoff with a zero application rate is {0}.";
    public const string ScheduleDoseAnswer = "At 100% growth potential, the requested dose is {0} per application.";
    public const string ScheduleReplacementAnswer = "The reviewed replacement covers {0} of the existing applications at {1}-day intervals. It keeps the four-week nitrogen reference of {2}.";

    readonly record struct ScheduleDate(DateOnly Date, decimal GrowthPotential, bool Planned, bool BelowCutoff);

    public static bool AsksForMonthlyTotals(string question) => Regex.IsMatch(question.Trim(), MonthlyQuestion,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool AsksForScheduleSummary(string question) => Regex.IsMatch(question.Trim(), ScheduleQuestion,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool AsksForFixedDates(string question) => Regex.IsMatch(question.Trim(), FixedDatesQuestion,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string DescribeFixedDates(PlannerGrowthSchedulePreviewDto preview, Func<string, string> translate)
    {
        var culture = CultureInfo.CurrentCulture;
        var dates = preview.Entries.Select(entry => entry.Date).Order().ToArray();
        IEnumerable<string> lines = dates.Length <= 12
            ? dates.Select(date => date.ToString("D", culture))
            : dates.GroupBy(date => new DateOnly(date.Year, date.Month, 1)).Select(month =>
                $"{month.Key.ToString("Y", culture)}\n{string.Join(", ", month.Select(date => date.Day.ToString(culture)))}.");
        var summary = string.Format(culture, translate(FixedDatesSummary), dates.Length);
        var readout = string.Join("\n", lines.Prepend(summary).Prepend(preview.ProductName));
        return preview.EarlierMidpointDate is { } midpoint
            ? readout + "\n" + string.Format(culture, translate(EarlierMidpointAnswer), midpoint.ToString("D", culture))
            : readout;
    }

    public static bool AsksForCutoffDates(string question) => Regex.IsMatch(question.Trim(), CutoffDatesQuestion,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string? ReadApplicationDate(string question)
    {
        var match = Regex.Match(question.Trim(), ApplicationDateQuestion, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? match.Groups["date"].Value + match.Groups["date2"].Value + match.Groups["date3"].Value : null;
    }

    public static IEnumerable<PlannerGrowthApplicationDate> ApplicationDateReadouts(IReadOnlyDictionary<string, string> answers)
    {
        foreach (var (iso, answer) in answers)
        {
            var date = DateOnly.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var day = AssistantCalendarDates.DayPattern(date.Day);
            var month = "(?:" + string.Join('|', AssistantCalendarDates.NamesForMonth(date.Month)) + ")";
            var dotted = FormattableString.Invariant($"{(date.Day < 10 ? "0?" : "")}{date.Day}\\.{(date.Month < 10 ? "0?" : "")}{date.Month}\\.{date.Year:0000}");
            var named = $@"(?:{month}\s+(?:the\s+)?{day}|(?:the\s+)?{day}\.?\s+(?:of\s+)?{month})";
            var year = date.Year.ToString("0000", CultureInfo.InvariantCulture);
            yield return new($@"^(?:{iso}|{dotted}|{named}(?:(?:\s*,\s*|\s+){year})?)$", answer);
        }
    }

    public static string? FindApplicationDate(IReadOnlyDictionary<string, string> answers, string date)
        => answers.TryGetValue(date, out var answer) ? answer
            : ApplicationDateReadouts(answers).Where(candidate => Regex.IsMatch(date, candidate.Pattern,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).Take(2).ToArray() is [var match] ? match.Answer : null;

    public static string? ReadNamedMonth(string question)
    {
        var match = Regex.Match(question.Trim(), NamedMonthQuestion, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var name = match.Groups["month"].Value.ToLowerInvariant();
        return match.Groups["year"] is { Success: true } year ? name + " " + year.Value : name;
    }

    public static IReadOnlyDictionary<string, string> DescribeNamedMonths(PlannerGrowthSchedulePreviewDto preview,
        Func<string, string> translate, Func<decimal, string> nitrogen)
        => DescribeNamedMonths(ByMonth(preview), translate, nitrogen);

    public static IReadOnlyDictionary<string, string>? DescribeAlternativeNamedMonths(PlannerNitrogenAlternativePreviewDto preview,
        Func<string, string> translate)
        => preview.Schedule.Entries.Count == 0 || preview.Options.FindCheaper && preview.CostComparison?.Result.Schedule is null
            ? null : DescribeNamedMonths(ByMonth(preview.Schedule.Entries.Select(entry =>
                (entry.Date, entry.GrowthPotentialPercent, entry.Rate > 0, entry.RequestedNitrogen, entry.DeliveredNitrogen))),
                translate, AlternativeNitrogen);

    static IReadOnlyDictionary<string, string> DescribeNamedMonths(IReadOnlyList<PlannerGrowthScheduleMonth> months,
        Func<string, string> translate, Func<decimal, string> nitrogen)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var group in months.GroupBy(month => month.Month.Month))
        {
            foreach (var month in group)
            {
                var answer = DescribeMonth(month, translate, nitrogen);
                foreach (var name in AssistantCalendarDates.NamesForMonth(group.Key))
                {
                    if (group.Count() == 1) result.Add(name, answer);
                    result.Add(FormattableString.Invariant($"{name} {month.Month.Year:0000}"), answer);
                }
            }
        }
        return result;
    }

    public static IReadOnlyDictionary<string, string> DescribeApplicationDates(PlannerGrowthSchedulePreviewDto preview,
        Func<string, string> translate, Func<decimal, string> nitrogen)
        => DescribeApplicationDates(preview.Entries.Select(entry => (entry.Date, entry.GrowthPotentialPercent, entry.BelowCutoff,
            entry.Rate > 0, entry.RequestedNitrogenGramsPerM2, entry.DeliveredNitrogenGramsPerM2)), preview.Request.CutoffPercent, translate, nitrogen);

    public static IReadOnlyDictionary<string, string>? DescribeAlternativeApplicationDates(PlannerNitrogenAlternativePreviewDto preview,
        Func<string, string> translate)
        => preview.Schedule.Entries.Count == 0 || preview.Options.FindCheaper && preview.CostComparison?.Result.Schedule is null
            ? null : DescribeApplicationDates(preview.Schedule.Entries.Select(entry => (entry.Date, entry.GrowthPotentialPercent, entry.BelowCutoff,
                entry.Rate > 0, entry.RequestedNitrogen, entry.DeliveredNitrogen)), preview.Options.CutoffPercent, translate, AlternativeNitrogen);

    static IReadOnlyDictionary<string, string> DescribeApplicationDates(
        IEnumerable<(DateOnly Date, decimal GrowthPotential, bool BelowCutoff, bool Planned, decimal Requested, decimal Delivered)> entries,
        decimal cutoff, Func<string, string> translate, Func<decimal, string> nitrogen)
    {
        var culture = CultureInfo.CurrentCulture;
        return entries.GroupBy(entry => entry.Date).ToDictionary(
            day => day.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), day =>
            {
                var conditions = string.Format(culture, translate("{0}. Growth potential is {1}%. The cutoff is {2}%."),
                    day.Key.ToString("D", culture), FormatGrowthPotential(day.First().GrowthPotential), FormatGrowthPotential(cutoff));
                if (day.All(entry => entry.BelowCutoff))
                    return conditions + " " + translate("This date is below the cutoff and receives no nitrogen.");
                if (!day.Any(entry => entry.Planned))
                    return conditions + " " + translate("The preview has a zero application rate on this date.");
                return conditions + " " + string.Format(culture, translate("Requested nitrogen is {0}. The proposed rates deliver {1}."),
                    nitrogen(day.Sum(entry => entry.Requested)), nitrogen(day.Sum(entry => entry.Delivered)));
            });
    }

    public static IReadOnlyList<PlannerGrowthScheduleMonth> ByMonth(PlannerGrowthSchedulePreviewDto preview)
        => ByMonth(preview.Entries.Select(entry =>
            (entry.Date, entry.GrowthPotentialPercent, entry.Rate > 0, entry.RequestedNitrogenGramsPerM2, entry.DeliveredNitrogenGramsPerM2)));

    static IReadOnlyList<PlannerGrowthScheduleMonth> ByMonth(
        IEnumerable<(DateOnly Date, decimal GrowthPotentialPercent, bool Planned, decimal Requested, decimal Delivered)> entries)
        => entries.GroupBy(entry => new DateOnly(entry.Date.Year, entry.Date.Month, 1))
            .OrderBy(month => month.Key)
            .Select(month => new PlannerGrowthScheduleMonth(month.Key, month.First().GrowthPotentialPercent,
                month.Where(entry => entry.Planned).Select(entry => entry.Date).Distinct().Count(),
                month.Sum(entry => entry.Requested), month.Sum(entry => entry.Delivered))).ToArray();

    public static string Describe(PlannerGrowthSchedulePreviewDto preview, Func<string, string> translate, Func<decimal, string> nitrogen)
        => DescribeMonthly(ByMonth(preview), preview.ProductName, preview.Request.IntervalDays, preview.Request.CutoffPercent,
            preview.Request.NitrogenAtFullGrowthGramsPerM2, annualBasis: false, translate, nitrogen);

    public static string? DescribeAlternative(PlannerNitrogenAlternativePreviewDto preview, Func<string, string> translate,
        PlannerGrowthReadout readout = PlannerGrowthReadout.MonthlyTotals)
    {
        if (preview.Schedule.Entries.Count == 0 || preview.Options.FindCheaper && preview.CostComparison?.Result.Schedule is null)
            return null;
        var title = translate("Alternative");
        var options = preview.Options;
        if (preview.GrassNitrogenBudget is { } budget && options.Season is { } season)
            return DescribeGrassAlternative(preview, budget, season, title, readout, translate);
        if (readout is PlannerGrowthReadout.Schedule or PlannerGrowthReadout.DatesBelowCutoff)
        {
            var dates = preview.Schedule.Entries.GroupBy(entry => entry.Date)
                .Select(group => new ScheduleDate(group.Key, group.First().GrowthPotentialPercent,
                    group.Any(entry => entry.Rate > 0), group.All(entry => entry.BelowCutoff))).ToArray();
            if (readout == PlannerGrowthReadout.DatesBelowCutoff)
                return DescribeCutoffDates(title, options.CutoffPercent, dates, translate);
            var fullGrowthDose = preview.Schedule.FullGrowthNitrogenPerApplication;
            var answer = DescribeSchedule(title, options.IntervalDays, options.CutoffPercent, AlternativeNitrogen(fullGrowthDose), dates, translate);
            if (NitrogenBasis(options.IntervalDays, fullGrowthDose, preview.Schedule.PreservesAnnualNitrogen, translate, AlternativeNitrogen) is { } basis)
                answer.Add(basis);
            if (preview.Schedule.PreservesAnnualNitrogen)
                answer.Add(string.Format(CultureInfo.CurrentCulture,
                    translate("Annual nitrogen was {0} in the original programme and is {1} in the alternative, in grams of nitrogen per square metre."),
                    preview.Schedule.SourceAnnualNitrogen.ToString("0.#########"), preview.Schedule.ProposedAnnualNitrogen.ToString("0.#########")));
            return string.Join("\n", answer);
        }
        var months = ByMonth(preview.Schedule.Entries.Select(entry =>
            (entry.Date, entry.GrowthPotentialPercent, entry.Rate > 0, entry.RequestedNitrogen, entry.DeliveredNitrogen)));
        return DescribeMonthly(months, title, options.IntervalDays, options.CutoffPercent, preview.Schedule.FullGrowthNitrogenPerApplication,
            preview.Schedule.PreservesAnnualNitrogen, translate, AlternativeNitrogen);
    }

    static string DescribeGrassAlternative(PlannerNitrogenAlternativePreviewDto preview, PlannerGrassNitrogenBudgetDto budget,
        Lib.Planning.GrowthScheduleSeason season, string title, PlannerGrowthReadout readout, Func<string, string> translate)
    {
        var culture = CultureInfo.CurrentCulture;
        var options = preview.Options;
        var window = string.Format(culture, translate("The schedule starts on {0:D} when spring GP crosses above {1}% and stops on {2:D} when autumn GP falls below {3}%."),
            options.StartDate, FormatGrowthPotential(season.StartAtPercent), budget.StopCrossingDate, FormatGrowthPotential(season.StopBelowPercent));
        if (readout == PlannerGrowthReadout.DatesBelowCutoff) return $"{title}\n{window}";
        var target = string.Format(culture, translate("The grass mixture and annual GP set a nitrogen target of {0}. Retained applications supply {1}. The replacement supplies {2}."),
            AlternativeNitrogen(budget.TargetGramsPerM2), AlternativeNitrogen(budget.RetainedGramsPerM2), AlternativeNitrogen(preview.Schedule.ProposedAnnualNitrogen));
        if (readout == PlannerGrowthReadout.Schedule)
        {
            var dates = preview.Schedule.Entries.Select(entry => entry.Date).Distinct().Count();
            var appliedDates = preview.Schedule.Entries.Where(entry => entry.Rate > 0).Select(entry => entry.Date).Distinct().Count();
            var timing = string.Format(culture, translate(ScheduleDatesAnswer), dates, options.IntervalDays, appliedDates);
            var dose = string.Format(culture, translate(ScheduleDoseAnswer), AlternativeNitrogen(preview.Schedule.FullGrowthNitrogenPerApplication));
            return string.Join("\n", title, timing, window, target, dose);
        }
        var months = ByMonth(preview.Schedule.Entries.Select(entry =>
            (entry.Date, entry.GrowthPotentialPercent, entry.Rate > 0, entry.RequestedNitrogen, entry.DeliveredNitrogen)));
        return string.Join("\n", months.Select(month => DescribeMonth(month, translate, AlternativeNitrogen))
            .Prepend(target).Prepend(window).Prepend(title));
    }

    static string AlternativeNitrogen(decimal value) => $"{value.ToString("0.############", CultureInfo.CurrentCulture)} g N/m²";

    static string DescribeMonthly(IReadOnlyList<PlannerGrowthScheduleMonth> months, string title, int intervalDays, decimal cutoffPercent,
        decimal fullGrowthDose, bool annualBasis, Func<string, string> translate, Func<decimal, string> nitrogen)
    {
        var culture = CultureInfo.CurrentCulture;
        var timing = string.Format(culture,
            translate("Applications are scheduled every {0} days. The nitrogen dose scales with growth potential. Dates below {1} percent receive no nitrogen."),
            intervalDays, FormatGrowthPotential(cutoffPercent));
        var basis = NitrogenBasis(intervalDays, fullGrowthDose, annualBasis, translate, nitrogen);
        var lines = months.Select(month => DescribeMonth(month, translate, nitrogen));
        return string.Join("\n", lines.Prepend(basis is null ? timing : $"{timing} {basis}").Prepend(title));
    }

    static string? NitrogenBasis(int intervalDays, decimal fullGrowthDose, bool annualBasis, Func<string, string> translate,
        Func<decimal, string> nitrogen)
    {
        var culture = CultureInfo.CurrentCulture;
        return annualBasis
            ? string.Format(culture, translate(MonthlyAnnualBasis), nitrogen(fullGrowthDose))
            : intervalDays > 0 ? string.Format(culture, translate(MonthlyFourWeekBasis),
                nitrogen(fullGrowthDose), nitrogen(fullGrowthDose * 28m / intervalDays)) : null;
    }

    static string DescribeMonth(PlannerGrowthScheduleMonth month, Func<string, string> translate, Func<decimal, string> nitrogen)
    {
        var culture = CultureInfo.CurrentCulture;
        return string.Format(culture, translate(MonthAnswer), month.Month.ToString("Y", culture),
            month.Applications, nitrogen(month.RequestedNitrogen), nitrogen(month.DeliveredNitrogen))
            + " " + string.Format(culture, translate(MonthGrowthAnswer), FormatGrowthPotential(month.GrowthPotentialPercent));
    }

    public static string DescribeSchedule(PlannerGrowthSchedulePreviewDto preview, Func<string, string> translate, Func<decimal, string> nitrogen)
    {
        var culture = CultureInfo.CurrentCulture;
        var request = preview.Request;
        var answer = DescribeSchedule(preview.ProductName, request.IntervalDays, request.CutoffPercent,
            nitrogen(request.NitrogenAtFullGrowthGramsPerM2), GrowthDates(preview), translate);
        if (preview.PreviousProgramme is { IntervalDays: > 0 } previous && preview.ReplacedEntries is { } replaced)
            answer.Add(string.Format(culture, translate(ScheduleReplacementAnswer), replaced.Count, previous.IntervalDays,
                nitrogen(previous.NitrogenAtFullGrowth * 28m / previous.IntervalDays)));
        else if (request.FixedProgramme is null && NitrogenBasis(request.IntervalDays, request.NitrogenAtFullGrowthGramsPerM2,
            false, translate, nitrogen) is { } basis)
            answer.Add(basis);
        return string.Join("\n", answer);
    }

    static List<string> DescribeSchedule(string title, int interval, decimal cutoff, string dose,
        IReadOnlyList<ScheduleDate> dates, Func<string, string> translate)
    {
        var culture = CultureInfo.CurrentCulture;
        var planned = dates.Count(entry => entry.Planned);
        var belowCutoff = dates.Count(entry => entry.BelowCutoff);
        var otherZero = dates.Count(entry => !entry.BelowCutoff && !entry.Planned);
        var answer = new List<string> {
            title,
            string.Format(culture, translate(ScheduleDatesAnswer), dates.Count, interval, planned),
            string.Format(culture, translate(ScheduleCutoffAnswer), belowCutoff, FormatGrowthPotential(cutoff)),
            string.Format(culture, translate(ScheduleDoseAnswer), dose)
        };
        if (otherZero > 0)
            answer.Add(string.Format(culture, translate(ScheduleOtherZeroAnswer), otherZero));
        return answer;
    }

    public static string DescribeCutoffDates(PlannerGrowthSchedulePreviewDto preview, Func<string, string> translate)
        => DescribeCutoffDates(preview.ProductName, preview.Request.CutoffPercent, GrowthDates(preview), translate);

    static ScheduleDate[] GrowthDates(PlannerGrowthSchedulePreviewDto preview)
        => preview.Entries.Select(entry => new ScheduleDate(entry.Date, entry.GrowthPotentialPercent, entry.Rate > 0, entry.BelowCutoff)).ToArray();

    static string FormatGrowthPotential(decimal percent) => percent.ToString("0.############################", CultureInfo.CurrentCulture);

    static string DescribeCutoffDates(string title, decimal cutoffPercent, IReadOnlyList<ScheduleDate> schedule, Func<string, string> translate)
    {
        var culture = CultureInfo.CurrentCulture;
        var omitted = schedule.Where(entry => entry.BelowCutoff).OrderBy(entry => entry.Date).ToArray();
        var cutoff = string.Format(culture, translate(ScheduleCutoffAnswer), omitted.Length, FormatGrowthPotential(cutoffPercent));
        var dates = omitted.Select(entry => $"{entry.Date.ToString("D", culture)} · {FormatGrowthPotential(entry.GrowthPotential)}%");
        return string.Join("\n", dates.Prepend(cutoff).Prepend(title));
    }
}
