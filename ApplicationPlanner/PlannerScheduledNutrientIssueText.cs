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
    const string FixRequest = @"(?:(?:how|where)\s+(?:can|do)\s+i\s+fix\s+(?:it|this|that)|what\s+do\s+i\s+need\s+to\s+fix|(?:wie|wo)\s+kann\s+ich\s+das\s+(?:beheben|korrigieren))";
    const string FixSuffix = @"(?:\s*(?:[,?.]\s*|\s+)(?<fix>(?:(?:and|und)\s+)?" + FixRequest + "))?";
    const string ReviewReference = @"for\s+that\s+scheduled\s+nutrient\s+review|zu\s+dieser\s+nährstoffprüfung";
    const string FollowUpReference = @"(?:(?<reference>" + ReviewReference + @")\s*[:,]\s*)?";
    public const string ExplicitFollowUpReferencePattern = @"^\s*(?:" + ReviewReference + @")\s*[:,]";
    const string FollowUpEnd = @"\s*[?.!]?\s*$";
    public const string FixFollowUpPattern = @"^\s*" + FollowUpReference + FixRequest + FollowUpEnd;
    static readonly Regex FixFollowUp = new(FixFollowUpPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static Match MatchFixFollowUp(string question) => question.Length <= 160 ? FixFollowUp.Match(question) : Match.Empty;
    public const string CategoryFollowUpPattern = @"^\s*" + FollowUpReference
        + @"(?:(?:show\s+)?only\s+(?:the\s+)?|which\s+of\s+those\s+(?:are\s+missing|lack|have)\s+(?:(?:a|their)\s+)?|(?:zeige\s+)?nur\s+(?:die\s+)?)"
        + @"(?:(?:missing\s+)?(?<density>densit(?:y|ies))|(?:missing\s+)?(?<analysis>nutrient\s+analys(?:is|es))|(?:missing\s+)?(?<unit>rate\s+units?)"
        + @"|(?<unverified>unverified\s+nutrient\s+(?:values|analysis))|(?:fehlende\s+)?(?<density>dichte(?:n)?)"
        + @"|(?:fehlende\s+)?(?<analysis>nährstoffanalysen?)|(?:fehlende\s+)?(?<unit>aufwandmengeneinheiten?)|(?<unverified>ungeprüfte\s+nährstoffwerte)"
        + @"|(?<schedule>scheduled\s+rate\s+issues|probleme\s+mit\s+terminierten\s+aufwandmengen))"
        + FixSuffix + FollowUpEnd;
    static readonly Regex CategoryFollowUp = new(CategoryFollowUpPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static Match MatchCategoryFollowUp(string question) => question.Length <= 200 && question.IndexOfAny(['\r', '\n']) < 0
        ? CategoryFollowUp.Match(question) : Match.Empty;
    public static bool ReferencesSavedIssueReview(string question) => question.IndexOfAny(['\r', '\n']) < 0
        && (MatchFixFollowUp(question).Groups["reference"].Success || MatchCategoryFollowUp(question).Groups["reference"].Success);
    static readonly string ZoneAmountPeriod = $@"\s+(?:in|im)\s+(?<month>{AssistantCalendarDates.MonthNames})(?:\s+(?<year>\d{{4}}))?";
    static readonly string IssuePeriod = "(?:" + ZoneAmountPeriod
        + $@"|\s+(?:from|von)\s+(?<month>{AssistantCalendarDates.MonthNames})(?:\s+(?<year>\d{{4}}))?"
        + $@"\s+(?:through|to|bis)\s+(?<endMonth>{AssistantCalendarDates.MonthNames})(?:\s+(?<endYear>\d{{4}}))?)";

    static readonly Regex IssueQuestion = new(
        @"\A\s*(?:(?:what(?:\s+is|['’]s)\s+(?:incomplete|missing)(?:\s+(?:here|(?:in|from)\s+(?:(?:this|the)\s+)?(?:scheduled\s+)?(?:nutrient\s+)?totals))?|what\s+does\s+['""“]?incomplete['""”]?\s+mean|(?:why\s+(?:is|are)\s+(?:this|the|these)\s+(?:scheduled\s+)?(?:nutrient\s+)?totals?)\s+incomplete)"
        + @"|why\s+is\s+(?:my|the|this)\s+nutrient\s+review\s+incomplete|what\s+does\s+the\s+dash\s+mean(?:\s+in\s+the\s+nutrient\s+table)?"
        + @"|why\s+(?:is\s+(?:this|it)\s+(?:marked\s+)?incomplete|does\s+(?:this|it)\s+say\s+['‘""“]?incomplete['’""”]?)|what\s+is\s+making\s+(?:these|the)\s+(?:nutrient\s+)?totals\s+incomplete"
        + @"|what(?:\s+is|['’]s)\s+causing\s+(?:the|this)\s+['‘""“]?incomplete['’""”]?\s+(?:label|warning|message)"
        + @"|was\s+(?:ist\s+unvollständig|fehlt)(?:\s+hier)?|was\s+bedeutet\s+[„""“]?unvollständig[“""”]?|warum\s+sind\s+die\s+(?:nährstoff)?summen\s+unvollständig"
        + @"|warum\s+(?:ist\s+(?:das|es)\s+unvollständig|steht\s+hier\s+[„""“]?unvollständig[“""”]?)"
        + @"|was\s+bedeutet\s+der\s+strich\s+in\s+der\s+nährstofftabelle|qu['’]est-ce\s+qui\s+est\s+incomplet|¿?qué\s+está\s+incompleto|o\s+que\s+está\s+incompleto)"
        + FixSuffix + @"\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    const string ProductIssueStart = @"(?:what(?:\s+is|['’]s)\s+(?:incomplete|missing)|was\s+(?:ist\s+unvollständig|fehlt))";
    const string IssueNameLiteral = @"""[^""\r\n]{1,150}""|[“„][^“”""\r\n]{1,150}[“”""]|[^?!;\r\n]{1,150}?";
    const string IssueName = "(?<name>" + IssueNameLiteral + ")";
    const string IssueProductLead = @"\s+(?:for\s+(?:the\s+)?product|(?:bei|beim|für)\s+(?:dem\s+|das\s+)?produkt)\s+";
    const string IssueProductName = IssueProductLead + IssueName;
    static readonly Regex ProductQuestion = new(
        @"\A\s*" + ProductIssueStart + "(?:" + IssueProductName + "(?:" + IssuePeriod + ")?|"
        + IssuePeriod + IssueProductName + ")"
        + FixSuffix + @"\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    const string IssueAreaName = @"\s+(?:for\s+(?!(?:(?:the|this|my|our|an?)\s+)?(?:product|photo|image|attachment|pdf|report|plan)\b)"
        + @"(?:the\s+)?(?:(?:treatment\s+)?(?:area|group)\s+)?"
        + @"|in\s+(?:the\s+)?(?:area|group)\s+|(?:für|in)\s+(?:die\s+|der\s+)?(?:fläche|gruppe)\s+)" + IssueName;
    static readonly Regex AreaQuestion = new(
        @"\A\s*" + ProductIssueStart + "(?:" + IssueAreaName + "(?:" + IssuePeriod + ")?|"
        + IssuePeriod + IssueAreaName + ")" + FixSuffix + @"\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    const string ScopedProduct = IssueProductLead + "(?<product>" + IssueNameLiteral + ")";
    const string ScopedArea = @"\s+(?:(?:in|for)\s+(?:the\s+)?(?:(?:treatment\s+)?area|group)|(?:in|für)\s+(?:der|die)\s+(?:fläche|gruppe))\s+" + IssueName;
    static readonly string ScopedIssueModifiers = "(?:" + ScopedArea + "(?:" + IssuePeriod + ")?|"
        + IssuePeriod + "(?:" + ScopedArea + ")?)?";
    static readonly string ProductIssueModifiers = "(?:" + ScopedProduct + ScopedIssueModifiers
        + "|" + IssuePeriod + ScopedProduct + "(?:" + ScopedArea + ")?)";
    static readonly Regex ProductAreaQuestion = new(
        @"\A\s*" + ProductIssueStart + "(?:" + ScopedProduct + "(?:" + ScopedArea + "(?:" + IssuePeriod + ")?|"
        + IssuePeriod + ScopedArea + ")|" + IssuePeriod + ScopedProduct + ScopedArea + ")"
        + FixSuffix + @"\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    static readonly Regex FixQuestion = new(
        @"\A\s*(?:how\s+(?:can|do)\s+i\s+fix\s+(?:the\s+)?incomplete\s+(?:scheduled\s+)?nutrient\s+totals"
        + @"|wie\s+kann\s+ich\s+die\s+unvollständigen\s+nährstoffsummen\s+(?:beheben|korrigieren))\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    static readonly Regex IssueCategoryQuestion = new(
        @"\A\s*(?:(?:which|what)\s+(?:captured\s+|scheduled\s+)?products\s+(?:(?:are\s+missing|lack)\s+(?:a\s+|their\s+)?(?:(?<density>density)|(?<analysis>nutrient\s+analysis)|(?<unit>rate\s+units?))|have\s+(?<unverified>unverified\s+nutrient\s+(?:values|analysis)))"
        + @"|welchen\s+(?:erfassten\s+|geplanten\s+)?produkten\s+fehlt\s+(?:die\s+)?(?:(?<density>dichte)|(?<analysis>nährstoffanalyse)|(?<unit>aufwandmengeneinheit))"
        + @"|welche\s+(?:erfassten\s+|geplanten\s+)?produkte\s+haben\s+(?<unverified>ungeprüfte\s+nährstoffwerte)"
        + @"|(?<schedule>which\s+scheduled\s+rates\s+need\s+review|welche\s+terminierten\s+aufwandmengen\s+muss\s+ich\s+prüfen))"
        + ScopedIssueModifiers + FixSuffix + @"\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    static readonly Regex NutrientQuestion = new(
        @"\A\s*(?:why\s+is\s+(?<subject>.+?)\s+(?:missing|incomplete|blank|zero)|why\s+does\s+(?<subject>.+?)\s+show\s+(?:a\s+dash|zero|0)"
        + @"|warum\s+fehlt\s+(?<subject>.+?)|warum\s+steht\s+bei\s+(?<subject>.+?)\s+(?:ein\s+strich|null|0))"
        + "(?:" + ProductIssueModifiers + "|" + ScopedIssueModifiers + ")" + FixSuffix + @"\s*[?.!]?\s*\z",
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
        + @"|was\s+(?:ist\s+unvollständig|fehlt))" + IssuePeriod + FixSuffix + @"\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static (string Month, string? Year, string? EndMonth, string? EndYear)? ReadScheduledIssueMonthQuestion(string question)
    {
        var match = ReadProductAreaIssue(question) ?? ScheduledIssuePeriod.Match(question);
        if (!match.Success) match = ProductQuestion.Match(question);
        if (!match.Success && ReadAreaIssue(question) is { } area) match = area;
        if (!match.Success) match = ReadIssueCategoryMatch(question);
        if (!match.Success)
        {
            var nutrient = ReadNutrientIssueMatch(question);
            if (ReadNutrientSubject(nutrient.Groups["subject"].Value) is not null) match = nutrient;
        }
        string? Captured(string group) => match.Groups[group].Success ? match.Groups[group].Value : null;
        return Captured("month") is { } month ? (month, Captured("year"), Captured("endMonth"), Captured("endYear")) : null;
    }

    const string WholePlanAmountScope = @"\s+(?<whole>(?:(?:for|across)\s+(?:the\s+)?(?:whole|entire)\s+(?:plan|revision)"
        + @"|(?:für|über)\s+(?:den\s+|die\s+)?(?:gesamten|gesamte)\s+(?:plan|revision)))";
    const string AmountArea = "(?:" + WholePlanAmountScope + "|" + IssueAreaName + ")";
    static readonly string AmountScope = "(?:" + AmountArea + "(?:" + ZoneAmountPeriod + ")?|" + ZoneAmountPeriod + "(?:" + AmountArea + ")?)";

    static readonly Regex ZoneAmountQuestion = new(
        @"\A\s*(?:how\s+much\s+(?<subject>[^?!.\r\n]{1,60}?)\s+(?:was|have\s+we|did\s+we|has\s+been)\s+(?:(?<applied>appl(?:y|ied))|(?<scheduled>schedul(?:e|ed))|plan(?:ned)?)"
        + @"|wie\s+viel\s+(?<subject>[^?!.\r\n]{1,60}?)\s+(?:wurde|haben\s+wir)" + AmountScope
        + @"?\s+(?:(?<applied>ausgebracht)|(?<scheduled>terminiert)|geplant))" + AmountScope + @"?\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    const string EnglishCompare = @"\s+(?:and|versus|vs\.?)\s+";
    static readonly Regex ZoneComparisonQuestion = new(
        @"\A\s*(?:(?:please\s+)?compare\s+(?:the\s+)?(?:planned(?:,\s*(?<all>scheduled),?)?" + EnglishCompare + @"applied"
        + @"|(?<plannedScheduled>planned" + EnglishCompare + @"scheduled)|(?<scheduledApplied>scheduled" + EnglishCompare + @"applied))"
        + @"|(?:bitte\s+)?vergleiche\s+(?:den\s+)?(?:geplanten(?:,\s*(?<all>terminierten))?\s+und\s+ausgebrachten"
        + @"|(?<plannedScheduled>geplanten\s+und\s+terminierten)|(?<scheduledApplied>terminierten\s+und\s+ausgebrachten)))"
        + @"\s+(?<subject>[^?!.\r\n]{1,60}?)" + AmountScope + @"?\s*[?.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool IsZoneDeliveryQuestion(string question)
        => ZoneDeliveryQuestion.IsMatch(question) || ReadZoneAmountQuestion(question) is not null;

    const string ZoneDeliveryAreaEnd = @"(?:\s*:\s*|\s+)" + IssueName + @"\s*[.!]?\s*$";
    public const string ZoneDeliveryAreaReplyPattern = @"^\s*(?:for\s+that\s+nutrient\s+(?:comparison|review)\s*,?\s*(?:area|zone)|"
        + @"zu\s+dieser\s+nährstoffprüfung\s*,?\s*(?:fläche|zone))" + ZoneDeliveryAreaEnd;
    public const string ShortZoneDeliveryAreaReplyPattern = @"^\s*(?:area|zone|fläche)" + ZoneDeliveryAreaEnd;
    static readonly Regex ZoneDeliveryAreaReply = new(ZoneDeliveryAreaReplyPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex ShortZoneDeliveryAreaReply = new(ShortZoneDeliveryAreaReplyPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    public const string ZoneDeliveryOptionPattern = AssistantSeasonBaseCommand.NumberedChoice;
    static readonly Regex ZoneDeliveryOption = new(ZoneDeliveryOptionPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static int? ReadZoneDeliveryOption(string question)
        => question.Length <= 80 && question.IndexOfAny(['\r', '\n']) < 0
            && ZoneDeliveryOption.Match(question.Trim()) is { Success: true } choice
            ? AssistantSeasonBaseCommand.ReadChoicePosition(choice) : null;

    public static string? ReadZoneDeliveryAreaReply(string question, bool allowShort = false)
        => question.Length <= 250 && question.IndexOfAny(['\r', '\n']) < 0
            ? ReadIssueName(ZoneDeliveryAreaReply.Match(question))
                ?? (allowShort ? ReadIssueName(ShortZoneDeliveryAreaReply.Match(question)) : null) : null;

    public static bool IsSeasonZoneDeliveryRequest(string question)
        => ReadZoneAmountQuestion(question) is { Basis: not ApplicationPlanMonthlyDelivery.Basis.Scheduled } or { WholePlan: true }
            || ReadZoneDeliveryAreaReply(question) is not null;

    public enum ZoneComparison
    {
        PlannedApplied, PlannedScheduled, ScheduledApplied, All
    }

    public sealed record ZoneAmountQuery((string Term, bool IsCode) Nutrient, ApplicationPlanMonthlyDelivery.Basis Basis, string? Month, string? Year, string? Area)
    {
        public ZoneComparison? Comparison { get; init; }
        public bool WholePlan { get; init; }
    }

    public static ZoneAmountQuery? ReadZoneAmountQuestion(string question)
        => ReadAmountQuestion(question) is { } amount && (amount.WholePlan || amount.Basis != ApplicationPlanMonthlyDelivery.Basis.Scheduled || amount.Month is not null)
            ? amount : null;

    public static ZoneAmountQuery? ReadScheduledAmountQuestion(string question)
        => ReadAmountQuestion(question) is { Basis: ApplicationPlanMonthlyDelivery.Basis.Scheduled } amount ? amount : null;

    static ZoneAmountQuery? ReadAmountQuestion(string question)
    {
        if (question.Length > 320 || PlannerAlternativeScheduleCommand.ReferencesAttachment(question)) return null;
        var match = ZoneAmountQuestion.Match(question);
        var comparison = !match.Success;
        if (comparison) match = ZoneComparisonQuestion.Match(question);
        if (!match.Success || ReadNutrientSubject(match.Groups["subject"].Value) is not { } nutrient
            || match.Groups["month"].Captures.Count > 1
            || match.Groups["name"].Captures.Count + match.Groups["whole"].Captures.Count > 1)
            return null;
        var basis = match.Groups["applied"].Success ? ApplicationPlanMonthlyDelivery.Basis.Applied
            : match.Groups["scheduled"].Success ? ApplicationPlanMonthlyDelivery.Basis.Scheduled : ApplicationPlanMonthlyDelivery.Basis.Intended;
        return new(nutrient, basis, match.Groups["month"].Success ? match.Groups["month"].Value : null,
            match.Groups["year"].Success ? match.Groups["year"].Value : null, ReadIssueName(match))
            {
                WholePlan = match.Groups["whole"].Success,
                Comparison = !comparison ? null : match.Groups["all"].Success ? ZoneComparison.All
                    : match.Groups["plannedScheduled"].Success ? ZoneComparison.PlannedScheduled
                    : match.Groups["scheduledApplied"].Success ? ZoneComparison.ScheduledApplied : ZoneComparison.PlannedApplied
            };
    }

    public static bool IsQuestion(string question)
        => IssueQuestion.IsMatch(question) || FixQuestion.IsMatch(question) || MatchFixFollowUp(question).Success || ReadProductQuestion(question) is not null
            || MatchCategoryFollowUp(question).Success || ReadAreaQuestion(question) is not null
            || ReadNutrientQuestion(question) is not null || ReadIssueCategoryQuestion(question) is not null
            || ReadScheduledIssueMonthQuestion(question) is not null;

    static Match ReadIssueCategoryMatch(string question) => question.Length <= 320 && !PlannerAlternativeScheduleCommand.ReferencesAttachment(question)
        ? IssueCategoryQuestion.Match(question) : Match.Empty;

    static Match ReadNutrientIssueMatch(string question) => question.Length <= 320 && !PlannerAlternativeScheduleCommand.ReferencesAttachment(question)
        ? NutrientQuestion.Match(question) : Match.Empty;

    public static PlannerSeasonNutrientIssueKind? ReadIssueCategoryQuestion(string question) => ReadIssueCategory(ReadIssueCategoryMatch(question));

    public static PlannerSeasonNutrientIssueKind? ReadIssueCategory(Match match) => !match.Success ? null
        : match.Groups["density"].Success ? PlannerSeasonNutrientIssueKind.MissingDensity
        : match.Groups["analysis"].Success ? PlannerSeasonNutrientIssueKind.NoAnalysis
        : match.Groups["unit"].Success ? PlannerSeasonNutrientIssueKind.MissingRateUnit
        : match.Groups["schedule"].Success ? PlannerSeasonNutrientIssueKind.Schedule : PlannerSeasonNutrientIssueKind.UnverifiedAnalysis;

    public static (string Term, bool IsCode)? ReadNutrientQuestion(string question)
        => ReadNutrientSubject(ReadNutrientIssueMatch(question).Groups["subject"].Value);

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
            || ReadAreaIssue(question)?.Groups["fix"].Success == true
            || ReadNutrientIssueMatch(question).Groups["fix"].Success
            || ReadIssueCategoryMatch(question).Groups["fix"].Success
            || ScheduledIssuePeriod.Match(question).Groups["fix"].Success;

    public static string? ReadProductQuestion(string question)
    {
        if (ReadProductAreaIssue(question) is { } scoped) return ReadIssueName(scoped, "product");
        var nutrient = ReadNutrientIssueMatch(question);
        return ReadNutrientSubject(nutrient.Groups["subject"].Value) is not null
            ? ReadIssueName(nutrient, "product")
            : ReadIssueName(ProductQuestion.Match(question));
    }

    public static string? ReadAreaQuestion(string question)
    {
        if (ReadAreaIssue(question) is { } match) return ReadIssueName(match);
        if (ReadIssueName(ReadIssueCategoryMatch(question)) is { } categoryArea) return categoryArea;
        var nutrient = ReadNutrientIssueMatch(question);
        return ReadNutrientSubject(nutrient.Groups["subject"].Value) is not null ? ReadIssueName(nutrient) : null;
    }

    static Match? ReadProductAreaIssue(string question)
        => question.Length <= 400 && ProductAreaQuestion.Match(question) is { Success: true } match
            && !PlannerAlternativeScheduleCommand.ReferencesAttachment(question) ? match : null;

    static Match? ReadAreaIssue(string question)
        => ReadProductAreaIssue(question) ?? (question.Length <= 320 && AreaQuestion.Match(question) is { Success: true } match
            && !ProductQuestion.IsMatch(question) && !PlannerAlternativeScheduleCommand.ReferencesAttachment(question) ? match : null);

    static string? ReadIssueName(Match match, string group = "name")
    {
        if (!match.Success) return null;
        var name = match.Groups[group].Value.Trim().Trim('"', '“', '”', '„').Trim();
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
