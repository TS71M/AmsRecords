using System.Globalization;
using System.Text.RegularExpressions;
using AmsRecords.Assistant;
using Lib.Planning;

namespace AmsRecords.ApplicationPlanner;

public static class PlannerScheduledNutrientIssueText
{
    static readonly HashSet<string> NutrientNames = PlannerNutrientNames.Codes.SelectMany(PlannerNutrientNames.Names)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> NutrientCodes = PlannerNutrientNames.Codes.ToHashSet(StringComparer.OrdinalIgnoreCase);
    const string FixRequest = @"(?:(?:how|where)\s+(?:can|do)\s+i\s+fix\s+(?:it|this)|what\s+do\s+i\s+need\s+to\s+fix|(?:wie|wo)\s+kann\s+ich\s+das\s+(?:beheben|korrigieren))";
    const string FixSuffix = @"(?:\s*(?:[,?.]\s*|\s+)(?<fix>(?:(?:and|und)\s+)?" + FixRequest + "))?";
    static readonly string ZoneAmountPeriod = $@"\s+(?:in|im)\s+(?<month>{AssistantCalendarDates.MonthNames})(?:\s+(?<year>\d{{4}}))?";

    static readonly Regex IssueQuestion = new(
        @"\A\s*(?:(?:what(?:\s+is|['’]s)\s+(?:incomplete|missing)(?:\s+(?:here|(?:in|from)\s+(?:(?:this|the)\s+)?(?:scheduled\s+)?(?:nutrient\s+)?totals))?|what\s+does\s+['""“]?incomplete['""”]?\s+mean|(?:why\s+(?:is|are)\s+(?:this|the|these)\s+(?:scheduled\s+)?(?:nutrient\s+)?totals?)\s+incomplete)"
        + @"|why\s+is\s+(?:my|the|this)\s+nutrient\s+review\s+incomplete|what\s+does\s+the\s+dash\s+mean(?:\s+in\s+the\s+nutrient\s+table)?"
        + @"|why\s+(?:is\s+(?:this|it)\s+(?:marked\s+)?incomplete|does\s+(?:this|it)\s+say\s+['‘""“]?incomplete['’""”]?)|what\s+is\s+making\s+(?:these|the)\s+(?:nutrient\s+)?totals\s+incomplete"
        + @"|was\s+(?:ist\s+unvollständig|fehlt)(?:\s+hier)?|was\s+bedeutet\s+[„""“]?unvollständig[“""”]?|warum\s+sind\s+die\s+(?:nährstoff)?summen\s+unvollständig"
        + @"|warum\s+(?:ist\s+(?:das|es)\s+unvollständig|steht\s+hier\s+[„""“]?unvollständig[“""”]?)"
        + @"|was\s+bedeutet\s+der\s+strich\s+in\s+der\s+nährstofftabelle)"
        + FixSuffix + @"\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    const string ProductIssueStart = @"(?:what(?:\s+is|['’]s)\s+(?:incomplete|missing)|was\s+(?:ist\s+unvollständig|fehlt))";
    const string IssueProductName = @"\s+(?:for\s+(?:the\s+)?product|(?:bei|beim|für)\s+(?:dem\s+|das\s+)?produkt)"
        + @"\s+(?<name>""[^""\r\n]{1,150}""|[“„][^“”""\r\n]{1,150}[“”""]|[^?!;\r\n]{1,150}?)";
    static readonly Regex ProductQuestion = new(
        @"\A\s*" + ProductIssueStart + "(?:" + IssueProductName + "(?:" + ZoneAmountPeriod + ")?|"
        + ZoneAmountPeriod + IssueProductName + ")"
        + FixSuffix + @"\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    static readonly Regex FixQuestion = new(
        @"\A\s*(?:how\s+(?:can|do)\s+i\s+fix\s+(?:the\s+)?incomplete\s+(?:scheduled\s+)?nutrient\s+totals"
        + @"|wie\s+kann\s+ich\s+die\s+unvollständigen\s+nährstoffsummen\s+(?:beheben|korrigieren))\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    static readonly Regex IssueCategoryQuestion = new(
        @"\A\s*(?:(?:which|what)\s+(?:captured\s+|scheduled\s+)?products\s+(?:(?:are\s+missing|lack)\s+(?:a\s+|their\s+)?(?:(?<density>density)|(?<analysis>nutrient\s+analysis)|(?<unit>rate\s+units?))|have\s+(?<unverified>unverified\s+nutrient\s+(?:values|analysis)))"
        + @"|welchen\s+(?:erfassten\s+|geplanten\s+)?produkten\s+fehlt\s+(?:die\s+)?(?:(?<density>dichte)|(?<analysis>nährstoffanalyse)|(?<unit>aufwandmengeneinheit))"
        + @"|welche\s+(?:erfassten\s+|geplanten\s+)?produkte\s+haben\s+(?<unverified>ungeprüfte\s+nährstoffwerte))"
        + "(?:" + ZoneAmountPeriod + ")?" + FixSuffix + @"\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    static readonly Regex NutrientQuestion = new(
        @"\A\s*(?:why\s+is\s+(?<subject>.+?)\s+(?:missing|incomplete|blank|zero)|why\s+does\s+(?<subject>.+?)\s+show\s+(?:a\s+dash|zero|0)"
        + @"|warum\s+fehlt\s+(?<subject>.+?)|warum\s+steht\s+bei\s+(?<subject>.+?)\s+(?:ein\s+strich|null|0))"
        + FixSuffix + @"\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    static readonly Regex NutrientSubject = new(
        @"\A(?:(?i:(?:nutrient(?:\s+code)?|nährstoff(?:code)?))\s+(?<code>[A-Za-z][A-Za-z0-9]{0,11})"
        + @"|(?<code>[A-Z][a-z]?|[A-Za-z]+[0-9][A-Za-z0-9]{0,9}))\z",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    static readonly Regex ZoneDeliveryQuestion = new(
        @"\A\s*(?:why\s+(?:are\s+(?:the\s+)?(?:planned|applied)\s+(?:nutrient\s+)?totals|is\s+(?:the\s+)?(?:planned|applied)\s+column)\s+(?:unavailable|incomplete)"
        + @"|warum\s+sind\s+die\s+(?:geplanten|ausgebrachten)\s+nährstoffsummen\s+(?:nicht\s+verfügbar|unvollständig))\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    static readonly Regex ScheduledIssuePeriod = new(
        @"\A\s*(?:what(?:\s+is|['’]s)\s+(?:incomplete|missing)|why\s+are\s+(?:the\s+)?(?:scheduled\s+)?nutrient\s+totals\s+incomplete"
        + @"|was\s+(?:ist\s+unvollständig|fehlt))" + ZoneAmountPeriod + FixSuffix + @"\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static (string Month, string? Year)? ReadScheduledIssueMonthQuestion(string question)
    {
        var match = ScheduledIssuePeriod.Match(question);
        if (!match.Success) match = ProductQuestion.Match(question);
        if (!match.Success) match = IssueCategoryQuestion.Match(question);
        return match.Groups["month"].Success ? (match.Groups["month"].Value,
            match.Groups["year"].Success ? match.Groups["year"].Value : null) : null;
    }

    static readonly Regex ZoneAmountQuestion = new(
        @"\A\s*(?:how\s+much\s+(?<subject>[^?!.\r\n]{1,60}?)\s+(?:was|have\s+we|did\s+we|has\s+been)\s+(?:(?<applied>appl(?:y|ied))|(?<scheduled>schedul(?:e|ed))|plan(?:ned)?)"
        + @"|wie\s+viel\s+(?<subject>[^?!.\r\n]{1,60}?)\s+(?:wurde|haben\s+wir)(?:" + ZoneAmountPeriod
        + @")?\s+(?:(?<applied>ausgebracht)|(?<scheduled>terminiert)|geplant))(?:" + ZoneAmountPeriod + @")?\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool IsZoneDeliveryQuestion(string question)
        => ZoneDeliveryQuestion.IsMatch(question) || ReadZoneAmountQuestion(question) is not null;

    public sealed record ZoneAmountQuery((string Term, bool IsCode) Nutrient, ApplicationPlanMonthlyDelivery.Basis Basis, string? Month, string? Year);

    public static ZoneAmountQuery? ReadZoneAmountQuestion(string question)
        => ReadAmountQuestion(question) is { } amount && (amount.Basis != ApplicationPlanMonthlyDelivery.Basis.Scheduled || amount.Month is not null)
            ? amount : null;

    public static (string Term, bool IsCode)? ReadAnnualScheduledAmountQuestion(string question)
        => ReadAmountQuestion(question) is { Basis: ApplicationPlanMonthlyDelivery.Basis.Scheduled, Month: null } amount ? amount.Nutrient : null;

    static ZoneAmountQuery? ReadAmountQuestion(string question)
    {
        if (question.Length > 180) return null;
        var match = ZoneAmountQuestion.Match(question);
        if (!match.Success || ReadNutrientSubject(match.Groups["subject"].Value) is not { } nutrient
            || match.Groups["month"].Captures.Count > 1)
            return null;
        var basis = match.Groups["applied"].Success ? ApplicationPlanMonthlyDelivery.Basis.Applied
            : match.Groups["scheduled"].Success ? ApplicationPlanMonthlyDelivery.Basis.Scheduled : ApplicationPlanMonthlyDelivery.Basis.Intended;
        return new(nutrient, basis, match.Groups["month"].Success ? match.Groups["month"].Value : null,
            match.Groups["year"].Success ? match.Groups["year"].Value : null);
    }

    public static bool IsQuestion(string question)
        => IssueQuestion.IsMatch(question) || FixQuestion.IsMatch(question) || ReadProductQuestion(question) is not null
            || ReadNutrientQuestion(question) is not null || ReadIssueCategoryQuestion(question) is not null
            || ReadScheduledIssueMonthQuestion(question) is not null;

    public static PlannerSeasonNutrientIssueKind? ReadIssueCategoryQuestion(string question)
    {
        var match = IssueCategoryQuestion.Match(question);
        if (!match.Success) return null;
        if (match.Groups["density"].Success) return PlannerSeasonNutrientIssueKind.MissingDensity;
        if (match.Groups["analysis"].Success) return PlannerSeasonNutrientIssueKind.NoAnalysis;
        return match.Groups["unit"].Success ? PlannerSeasonNutrientIssueKind.MissingRateUnit : PlannerSeasonNutrientIssueKind.UnverifiedAnalysis;
    }

    public static (string Term, bool IsCode)? ReadNutrientQuestion(string question)
    {
        if (question.Length > 180) return null;
        return ReadNutrientSubject(NutrientQuestion.Match(question).Groups["subject"].Value);
    }

    static (string Term, bool IsCode)? ReadNutrientSubject(string input)
    {
        var subject = input.Trim();
        for (var digit = 0; digit <= 9; digit++)
            subject = subject.Replace((char)('₀' + digit), (char)('0' + digit));
        var code = NutrientSubject.Match(subject).Groups["code"].Value;
        if (code.Length > 0) return (code.ToUpperInvariant(), true);
        if (NutrientCodes.Contains(subject)) return (subject.ToUpperInvariant(), true);
        subject = Regex.Replace(subject, @"\s+", " ");
        return NutrientNames.Contains(subject) ? (subject, false) : null;
    }

    public static bool MatchesNutrient(string code, (string Term, bool IsCode) nutrient)
        => nutrient.IsCode ? string.Equals(code, nutrient.Term, StringComparison.OrdinalIgnoreCase)
            : PlannerNutrientNames.Names(code).Contains(nutrient.Term, StringComparer.OrdinalIgnoreCase);

    public static bool RequestsFix(string question)
        => FixQuestion.IsMatch(question) || IssueQuestion.Match(question).Groups["fix"].Success
            || ProductQuestion.Match(question).Groups["fix"].Success
            || NutrientQuestion.Match(question).Groups["fix"].Success
            || IssueCategoryQuestion.Match(question).Groups["fix"].Success
            || ScheduledIssuePeriod.Match(question).Groups["fix"].Success;

    public static string? ReadProductQuestion(string question)
    {
        var match = ProductQuestion.Match(question);
        if (!match.Success) return null;
        var name = match.Groups["name"].Value.Trim().Trim('"', '“', '”', '„').Trim();
        return name.Length == 0 ? null : name;
    }

    public static string Describe(PlannerSeasonNutrientIssueDto issue, Func<string, string> text)
    {
        var key = issue.Kind switch
        {
            PlannerSeasonNutrientIssueKind.MissingDensity => "Captured density is needed to calculate: {0}.",
            PlannerSeasonNutrientIssueKind.UnverifiedAnalysis => "Captured nutrient analysis needs review: {0}.",
            PlannerSeasonNutrientIssueKind.NoAnalysis => "No frozen nutrient analysis available.",
            PlannerSeasonNutrientIssueKind.MissingRateUnit => "Product unit is unavailable.",
            PlannerSeasonNutrientIssueKind.MissingProduct => "Some applications have no product in this overview. Review the season grid.",
            _ => "Review scheduled rates"
        };
        var description = text(key);
        return issue.Kind is PlannerSeasonNutrientIssueKind.MissingDensity or PlannerSeasonNutrientIssueKind.UnverifiedAnalysis
            ? string.Format(CultureInfo.CurrentUICulture, description, string.Join(", ", issue.NutrientCodes))
            : description;
    }
}
