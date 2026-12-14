using System.Text.RegularExpressions;
using Ams.Shared.Assistant;
using Lib.Enums;
using Lib.Lookups;
using Lib.Models;
using Lib.Utilities;

namespace AmsRecords.Assistant;

public static class AssistantSavedLabAdviceCommand
{
    public const string WaterComparisonTool = "water_comparison";
    public const string SoilComparisonTool = "soil_comparison";
    public const string SoilSurfaceComparisonTool = "soil_surface_comparison";
    public enum ComparisonReadout { Changes, NewlyOutsideLimits, StillOutsideLimits, ReturnedWithinLimits, NotComparable, Priorities }

    public static bool IsLimitComparisonReadout(ComparisonReadout? readout) =>
        readout is ComparisonReadout.NewlyOutsideLimits or ComparisonReadout.StillOutsideLimits or ComparisonReadout.ReturnedWithinLimits
            or ComparisonReadout.Priorities;
    public const string EnglishReviewLead = @"(?:(?:can|could|would)\s+you\s+)?(?:please\s+)?(?:analy[sz]e|interpret|review|take\s+a\s+look\s+at)";
    public const string EnglishLead = EnglishReviewLead + @"\s+(?:my|our|the)\s+";
    const string GermanOwner = @"(?:mein(?:e[nrms]?)?|unser(?:e[nrms]?)?|den|die|das)\s+";
    public const string GermanLead = @"(?:bitte\s+)?(?:analysiere|prüfe|interpretiere)\s+" + GermanOwner;
    public const string GermanReviewQuestionLead = @"(?:kannst\s+du|können\s+sie|könntest\s+du|könnten\s+sie)\s+(?:bitte\s+)?";
    public const string GermanReviewQuestionVerb = @"\s+(?:bitte\s+)?(?:analysieren|prüfen|interpretieren|auswerten)";
    const string Latest = @"(?:latest|most recent)\s+";
    const string LatestGerman = @"(?:letzte[nrms]?|neueste[nrms]?)\s+";
    public const string SavedGerman = @"gespeicherte[nrms]?\s+";
    const string EnglishFamily = @"soil|(?:irrigation\s+)?water";
    const string GermanFamily = @"boden|(?:bewässerungs)?wasser";
    const string EnglishReportName = @"(?:reports?|samples?|tests?|results?)";
    const string EnglishPairJoin = @"\s+and\s+(?:(?:my|our|the)\s+)?(?:" + Latest + @")?(?:saved\s+)?";
    const string EnglishPair = @"(?:soil(?:\s+" + EnglishReportName + ")?" + EnglishPairJoin + @"(?:irrigation\s+)?water\s+" + EnglishReportName
        + @"|(?:irrigation\s+)?water(?:\s+" + EnglishReportName + ")?" + EnglishPairJoin + @"soil\s+" + EnglishReportName + ")";
    const string GermanPair = @"(?:(?:bodenprobe|bodenanalyse)\s+und\s+(?:(?:meinen|unseren|den)\s+)?(?:(?:letzten|neuesten)\s+)?(?:bewässerungs)?wasserbericht|boden\s*[-–]\s*und\s+(?:bewässerungs)?wasser(?:ergebnisse?|analysen?|berichte?|tests?|proben?))";
    public const string Recommendation = @"(?:\s*[,.;?]?\s+(?:and\s+(?:recommend|suggest)\s+(?:the\s+)?next\s+steps|(?:and\s+)?what\s+(?:would\s+(?:you\s+recommend|be\s+your\s+recommendation)|should\s+(?:i|we)\s+do(?:\s+(?:next|first))?)|und\s+empfiehl\s+(?:die\s+)?nächsten\s+schritte|(?:und\s+)?was\s+(?:würdest\s+du\s+empfehlen|wäre\s+(?:deine|ihre)\s+empfehlung|soll(?:en)?\s+(?:ich|wir)\s+(?:(?:jetzt|zuerst)\s+)?tun)))";
    public const string End = @"\s*[.!?]?\s*$";
    const string AttachmentSource = @"\b(?:(?:attached|uploaded)\s+(?:(?:soil|water|lab)\s+)?(?:report|pdf|file|document|image|photo)|(?:angehängt\w*|hochgeladen\w*)\s+(?:bericht|pdf|datei|dokument|bild|foto))\b";
    const string WithoutAttachmentSource = @"(?![^\r\n]*" + AttachmentSource + ")";

    const string EnglishAdviceSource = @"(?:based\s+on|given|using|from)\s+(?:my|our|the)\s+";
    const string GermanAdviceSource = @"(?:anhand|angesichts|auf\s+(?:basis|grundlage))\s+(?:mein(?:er|em|es)|unser(?:er|em|es)|der|dem|des)\s+";
    const string LatestEnglishSource = EnglishAdviceSource + Latest + @"(?:saved\s+)?";
    const string LatestGermanSource = GermanAdviceSource + LatestGerman + "(?:" + SavedGerman + ")?";
    const string AdviceFirstEnglish = AdviceQuestion + @"\s+" + LatestEnglishSource;
    const string AdviceFirstGerman = AdviceQuestion + @"\s+" + LatestGermanSource;
    const string SourceFirstQuestion = @"(?:[ \t]*,[ \t]*|[ \t]+)" + AdviceQuestion;
    const string EnglishAdviceResult = @"\s+(?:reports?|samples?|tests?|results?)";
    const string GermanAdviceResult = @"(?:berichte?|proben?|analysen?|ergebnis(?:se)?)";
    const string AdviceFirstPair = "(?:" + AdviceFirstEnglish + EnglishPair + "|" + AdviceFirstGerman + GermanPair + ")";
    const string SourceFirstPair = "(?:" + LatestEnglishSource + EnglishPair + "|" + LatestGermanSource + GermanPair + ")" + SourceFirstQuestion;
    const string GermanOwnedAdviceSource = @"(?:anhand|angesichts|auf\s+(?:basis|grundlage))\s+(?:mein(?:er|em|es|en)|unser(?:er|em|es|en))\s+";
    const string InterleavedGermanAdvice = @"was\s+(?:würdest\s+du|würden\s+sie)\s+" + GermanOwnedAdviceSource;
    const string GermanAdviceVerb = @"\s+empfehlen";
    const string GermanOwnedAdviceResult = @"(?:berichte?n?|proben?|analysen?|ergebnisse?n?)";
    const string OwnedAdviceCore = "(?:" + AdviceQuestion + @"\s+(?:(?:based\s+on|given|using|from)\s+(?:my|our)\s+(?:saved\s+)?"
        + "(?<ownedEnglishFamily>" + EnglishFamily + ")" + EnglishAdviceResult
        + "|" + GermanOwnedAdviceSource + "(?:" + SavedGerman + ")?(?<ownedGermanFamily>" + GermanFamily + ")" + GermanOwnedAdviceResult + ")"
        + "|" + InterleavedGermanAdvice + "(?:" + SavedGerman + ")?(?<interleavedGermanFamily>" + GermanFamily + ")"
        + GermanOwnedAdviceResult + GermanAdviceVerb
        + @"|how\s+do\s+(?:my|our)\s+(?:saved\s+)?(?<lookEnglishFamily>" + EnglishFamily + ")" + EnglishAdviceResult + @"\s+look"
        + @"|what\s+(?:stands\s+out|needs\s+attention)\s+in\s+(?:my|our)\s+(?:saved\s+)?(?<lookEnglishFamily>" + EnglishFamily + ")" + EnglishAdviceResult
        + @"|wie\s+sehen\s+(?:meine|unsere)\s+(?:gespeicherten\s+)?(?<lookGermanFamily>" + GermanFamily + ")"
        + @"(?:werte|ergebnisse|analysen|berichte|proben)\s+aus)";
    const string LatestGermanSingle = LatestGerman + "(?:" + SavedGerman + ")?(?<german>" + GermanFamily + ")" + GermanAdviceResult;
    const string LatestGermanPair = LatestGerman + "(?:" + SavedGerman + ")?" + GermanPair;

    const string LatestSingleLead = "(?:" + EnglishLead + Latest + @"(?:saved\s+)?(?<english>" + EnglishFamily + ")" + EnglishAdviceResult
        + "|" + GermanLead + LatestGermanSingle + "|" + GermanReviewQuestionLead + GermanOwner + LatestGermanSingle + GermanReviewQuestionVerb + ")";
    const string LatestSingleAdviceFirst = "(?:" + AdviceFirstEnglish + "(?<english>" + EnglishFamily + ")" + EnglishAdviceResult
        + "|" + AdviceFirstGerman + "(?<german>" + GermanFamily + ")" + GermanAdviceResult
        + "|" + InterleavedGermanAdvice + LatestGermanSingle + GermanAdviceVerb + ")";
    const string LatestSingleSourceFirst = "(?:" + LatestEnglishSource + "(?<english>" + EnglishFamily + ")" + EnglishAdviceResult
        + "|" + LatestGermanSource + "(?<german>" + GermanFamily + ")" + GermanAdviceResult + ")";
    const string ResultDetails = @"[.!?]\s+(?:give|show|tell)\s+(?:me\s+)?the\s+(?:measured\s+)?"
        + @"(?:phosphorus|nitrogen|potassium|magnesium|calcium|sodium|chloride|conductivity|pH|EC)\s+(?:value\s+)?(?:and|with)\s+(?:its\s+)?units?"
        + @"(?:,\s*compare\s+(?:it\s+)?with\s+(?:our|the)\s+(?:applicable\s+)?guideline)?"
        + @"(?:\s+and\s+(?:recommend|suggest)\s+(?:the\s+)?(?:practical\s+)?next\s+steps?)?";
    const string LatestReviewEnding = "(?:" + Recommendation + "|" + ResultDetails + ")?";
    public const string LatestSinglePattern = @"^\s*(?:" + LatestSingleLead + LatestReviewEnding + "|" + LatestSingleAdviceFirst
        + "|" + LatestSingleSourceFirst + SourceFirstQuestion + ")" + End;
    static readonly string SamplingRange = $@"\b(?:(?:sampled|collected|entnommen)\s+)?(?:from|between|during|vom|von|zwischen)\s+(?<start>{AssistantCalendarDates.DateLiteralPattern})"
        + $@"\s+(?:to|through|and|bis(?:\s+zum)?|und)\s+(?<end>{AssistantCalendarDates.DateLiteralPattern})(?![\p{{L}}\d]|[./-]\d)"
        + $@"(?<additional>\s+(?:to|through|and|bis|und|oder|or)\s+{AssistantCalendarDates.DateLiteralPattern})?";
    static readonly string SamplingMonth = $@"\b(?:(?:sampled|collected|entnommen)\s+)?(?:from|in|during|im|aus(?:\s+dem)?|vom|von)\s+(?<month>{AssistantCalendarDates.MonthNames})\b(?:\s+(?<year>\d{{4}})\b|(?!\s+\d))(?<additional>\s+(?:to|through|and|bis|und|oder|or)\s+(?:{AssistantCalendarDates.MonthNames}|\d{{4}}-\d{{2}}-\d{{2}})\b)?";
    static readonly string SamplingMonthRange = $@"\b(?:from|vom|von)\s+(?<firstMonth>{AssistantCalendarDates.MonthNames})(?:\s+(?<firstYear>\d{{4}}))?\s+(?:to|through|bis)\s+(?<lastMonth>{AssistantCalendarDates.MonthNames})\s+(?<lastYear>\d{{4}})\b(?<additional>\s+(?:to|through|and|bis|und|oder|or)\s+{AssistantCalendarDates.MonthNames}\b)?";
    const string SamplingCalendarYear = @"\b(?:from|in|during|for|im|aus(?:\s+dem)?|von)\s+(?:(?:the\s+)?(?:calendar\s+)?year\s+|(?:jahr|kalenderjahr)\s+)?(?<calendarYear>\d{4})\b(?![-./]\d)(?<additional>\s*(?:[-–—]|\b(?:to|through|and|bis|und|oder|or)\b)\s*\d{4}\b)?";
    public static readonly string SamplingPeriodPattern = $"(?:{SamplingRange}|{SamplingMonthRange}|{SamplingMonth}|{SamplingCalendarYear})";
    const string PairLookLead = @"how\s+do\s+(?:my|our)\s+";
    const string PairAttentionLead = @"what\s+(?:stands\s+out|needs\s+attention)\s+in\s+(?:my|our)\s+";
    const string PairActionLead = @"what\s+should\s+(?:i|we)\s+do\s+about\s+(?:my|our)\s+";
    const string GermanPairAttentionLead = @"was\s+fällt\s+in\s+(?:meinen|unseren)\s+";
    const string PairGreenLead = @"\s+(?:(?:for|on)\s+(?:the\s+)?green|(?:für|auf)\s+(?:(?:das|dem)\s+)?grün)\s+";
    const string PairGreenNumber = @"(?:[1-9][0-9]{0,2}|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    const string PairGreenSuffix = "(?:" + PairGreenLead + PairGreenNumber + ")";
    const string SavedPairOverview = "(?:" + PairLookLead + @"saved\s+" + EnglishPair + @"\s+look"
        + "|(?:" + PairAttentionLead + "|" + PairActionLead + @")saved\s+" + EnglishPair
        + "|" + GermanPairAttentionLead + @"gespeicherten\s+" + GermanPair + @"\s+auf)";
    const string PlainPairOverview = @"^\s*" + WithoutAttachmentSource + "(?:" + PairLookLead + EnglishPair + @"\s+look"
        + "|(?:" + PairAttentionLead + "|" + PairActionLead + ")" + EnglishPair
        + "|" + GermanPairAttentionLead + GermanPair + @"\s+auf)" + Recommendation + "?" + PairGreenSuffix + "?" + End;
    const string LatestPairCore = "(?:(?:" + EnglishLead + Latest + @"(?:saved\s+)?" + EnglishPair
        + "|" + GermanLead + LatestGermanPair + "|" + GermanReviewQuestionLead + GermanOwner + LatestGermanPair + GermanReviewQuestionVerb + ")" + Recommendation + "?"
        + "|" + AdviceFirstPair + "|" + SourceFirstPair + "|" + SavedPairOverview + Recommendation + "?)";
    public const string LatestPairPattern = @"^\s*" + LatestPairCore + PairGreenSuffix + "?" + End;

    public const string CourseLead = @"\s+(?:(?:on|at|for)\s+(?:the\s+)?(?:course|field)|(?:auf|für)\s+(?:(?:der|die)\s+)?anlage)\s+";
    const string QuotedCourseName = @"[""“„][^""“”„\r\n]{1,100}[""“”]";
    const string PlainCourseName = @"[\p{L}\p{N}][^""“”„\r\n!?;]{0,99}?";
    const string CourseName = "(?:" + QuotedCourseName + "|" + PlainCourseName + ")";
    const string OwnedReviewLead = "(?:" + EnglishLead + @"(?:saved\s+)?(?:" + EnglishFamily + ")" + EnglishAdviceResult
        + "|" + GermanLead + "(?:" + SavedGerman + ")?(?:" + GermanFamily + ")" + GermanOwnedAdviceResult
        + "|" + OwnedAdviceCore + ")";
    public static (string Instruction, string Course)? ReadNamedReview(string question)
    {
        if (question.Length > 500) return null;
        var match = Regex.Match(question, @"^\s*(?<review>" + LatestSingleLead + "|" + OwnedReviewLead + ")(?:" + CourseLead
            + @"|\s+(?:for|at|für|auf)\s+(?!(?:(?:my|our|the|das|dem|die|der|meine[nms]?|unsere[nms]?)\s+)?"
            + @"(?:course|field|anlage|greens?|grüns?|hole|loch|area|surface|fairways?|tees?|this|last|dies\w*|letzt\w*)\b))"
            + "(?<name>" + CourseName + ")(?<ending>" + LatestReviewEnding + ")" + End, Words);
        if (!match.Success) return null;
        var course = match.Groups["name"].Value.Trim().Trim('"', '“', '”', '„').Trim();
        if (course.Length == 0 || !char.IsLetter(course[0]) || Regex.IsMatch(course, SamplingPeriodPattern, Words)) return null;
        return (match.Groups["review"].Value + match.Groups["ending"].Value, course);
    }
    const string Course = "(?:" + CourseLead + CourseName + ")";
    static readonly string RangedPairLead = @"^\s*" + WithoutAttachmentSource
        + @"(?![^\r\n]*\b(?:this\s+(?:photo|image|pdf|attachment)|dies(?:es|en|e)\s+(?:foto|bild|pdf|anhang))\b)"
        + "(?:" + EnglishLead + "(?:" + Latest + @")?(?:saved\s+)?" + EnglishPair
        + "|" + GermanLead + "(?:" + LatestGerman + ")?(?:" + SavedGerman + ")?" + GermanPair + @")\s+" + SamplingPeriodPattern;
    const string GreenHole = @"(?:[0-9]{1,3}|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    public const string MehlichThreePattern = @"meh(?:lich|lig)[ -]*(?:3|three|drei)";
    const string RecentSoilMethod = @"(?:(?:" + MehlichThreePattern + @"|m3|cal|olsen)[ -]+)?";
    const string RecentEnglishSoil = @"(?:please\s+)?(?:compare|analy[sz]e)\s+(?:(?:the|our|my)\s+)?"
        + @"(?:two\s+(?:latest|most\s+recent)|(?:latest|most\s+recent|last)\s+two|(?:latest|most\s+recent)\s+and\s+(?:the\s+)?previous)\s+(?:saved\s+)?" + RecentSoilMethod
        + @"soil\s+(?:samples|results|tests|reports)(?:\s+(?:on|for)\s+green\s+(?<greenHole>" + GreenHole + "))?";
    const string RecentGermanSoil = @"(?:bitte\s+)?(?:vergleiche|analysiere)\s+die\s+(?:zwei\s+(?:letzten|neuesten|jüngsten)|(?:letzten|neuesten|jüngsten)\s+zwei|(?:neueste[n]?|jüngste[n]?)\s+und\s+(?:die\s+)?vorherige[n]?)\s+"
        + @"(?:gespeicherten\s+)?" + RecentSoilMethod + @"boden(?:proben|ergebnisse|tests|analysen)(?:\s+(?:auf|für)\s+grün\s+(?<gruenLoch>" + GreenHole + "))?";
    const string RecentSoilLead = @"^\s*(?:" + RecentEnglishSoil + "|" + RecentGermanSoil + ")";
    public static Match MatchRecentSoilPair(string question)
        => Regex.Match(question, RecentSoilLead + Recommendation + "?" + End, Words);

    const string SpatialSoilAnalyte = @"(?<analyte>[\p{L}][\p{L}\p{N} -]{0,79}?)";
    public static readonly string SoilExtractionMethodPattern = MehlichThreePattern + "|"
        + string.Join("|", SoilExtractMethods.All.SelectMany(item => new[] { item.Code, item.Name })
            .Distinct(StringComparer.OrdinalIgnoreCase).Select(name => Regex.Escape(name).Replace(@"\ ", @"[ \t]+")));
    static readonly string SpatialSoilMethod = @"(?<method>" + SoilExtractionMethodPattern + ")";
    const string SpatialSoilFirstGreen = @"(?<hole>" + GreenHole + ")";
    const string SpatialSoilSecondGreen = @"(?<secondHole>" + GreenHole + ")";
    static readonly string SpatialSoilDay = @"(?<day>" + AssistantCalendarDates.DateLiteralPattern + @"|\d{1,2}/\d{1,2}/\d{4})";
    static readonly string SpatialSoilLead = @"^\s*" + WithoutAttachmentSource + "(?:"
        + @"(?:please\s+)?compare\s+(?:" + SpatialSoilAnalyte + @"\s+in\s+)?(?:the\s+|my\s+)?(?:two\s+)?(?:saved\s+)?(?:"
        + SpatialSoilMethod + @"\s+)?soil\s+(?:samples|reports|tests|results)\s+(?:for|on|from)\s+green\s+"
        + SpatialSoilFirstGreen + @"\s+and\s+green\s+" + SpatialSoilSecondGreen + @"\s+(?:on|from|dated|collected\s+on)\s+"
        + @"|(?:bitte\s+)?vergleiche\s+(?:bitte\s+)?(?:" + SpatialSoilAnalyte + @"\s+in\s+)?(?:den\s+|die\s+|meine\s+)?"
        + @"(?:beiden\s+|zwei\s+)?(?:gespeicherten\s+)?(?:" + SpatialSoilMethod + @"[ -]+)?boden(?:proben|tests|analysen|ergebnisse)"
        + @"\s+(?:für|auf|von)\s+grün\s*" + SpatialSoilFirstGreen + @"\s+und\s+grün\s*" + SpatialSoilSecondGreen
        + @"\s+(?:vom|am|entnommen\s+am)\s+)"
        + SpatialSoilDay;
    public static readonly string SpatialSoilBrowserPattern = Regex.Replace(SpatialSoilLead + Course + "?" + End,
        @"\(\?<\w+>", "(?:");
    public static Match MatchSpatialSoilPair(string question)
        => question.Length <= 500 ? Regex.Match(question, SpatialSoilLead + End, Words, TimeSpan.FromMilliseconds(150)) : Match.Empty;
    public static bool IsSpatialSoilRequest(string question)
        => question.Length <= 500 && Regex.IsMatch(question, SpatialSoilBrowserPattern, Words, TimeSpan.FromMilliseconds(150));
    public const string RecentWaterPairLead = @"^\s*(?:(?:please\s+)?compare\s+(?:(?:the|our|my)\s+)?"
        + @"(?:two\s+(?:latest|most\s+recent)|(?:latest|most\s+recent|last)\s+two|(?<waterChronologicalEnglish>(?:latest|most\s+recent)\s+and\s+(?:the\s+)?previous))\s+"
        + @"(?:saved\s+)?(?:irrigation\s+)?water\s+(?:reports|samples|tests|results)\s+(?:titled|named|called|for)"
        + @"|(?:bitte\s+)?vergleiche\s+(?:bitte\s+)?(?:die\s+)?"
        + @"(?:zwei\s+(?:neuesten|jüngsten|letzten)|(?:neuesten|jüngsten|letzten)\s+zwei|(?<waterChronologicalGerman>(?:neuesten|jüngsten)\s+und\s+(?:die\s+)?vorherigen))\s+"
        + @"(?:gespeicherten\s+)?(?:bewässerungs)?wasser(?:berichte|proben|analysen|tests|ergebnisse)\s+(?:mit\s+dem\s+(?:titel|namen)|namens|für))\b";
    const string RecentWaterTitle = @"\s+(?<waterPairTitle>[^\r\n!?;]{1,254}?)";
    const string UntitledRecentWaterLead = @"^\s*(?:(?:please\s+)?compare\s+(?:(?:the|my|our)\s+)?"
        + @"(?:two\s+(?:latest|most\s+recent)|(?:latest|most\s+recent|last)\s+two|(?:latest|most\s+recent)\s+and\s+(?:the\s+)?previous)\s+"
        + @"(?:saved\s+)?(?:irrigation\s+)?water\s+(?:reports|samples|tests|results)"
        + @"|(?:bitte\s+)?vergleiche\s+(?:(?:die|meine|unsere)\s+)?"
        + @"(?:zwei\s+(?:neuesten|jüngsten|letzten)|(?:neuesten|jüngsten|letzten)\s+zwei|(?:neuesten|jüngsten)\s+und\s+(?:die\s+)?vorherigen)\s+"
        + @"(?:gespeicherten\s+)?(?:bewässerungs)?wasser(?:berichte|proben|analysen|tests|ergebnisse))";
    public static Match MatchRecentWaterPair(string question)
        => Regex.Match(question, RecentWaterPairLead + RecentWaterTitle + Recommendation + "?" + End, Words);
    public static bool IsUntitledRecentWaterPair(string question)
        => question.Length <= 500 && Regex.IsMatch(question, UntitledRecentWaterLead + Recommendation + "?" + End, Words);
    const string OpenWaterPreviousPair = @"^\s*(?:(?:please\s+)?compare\s+(?:this|the\s+(?:open|current))\s+"
        + @"(?:(?:saved|irrigation)\s+)*water\s+(?:report|sample|test)\s+(?:with|to|against)\s+(?:the\s+)?previous(?:\s+(?:report|sample|one))?"
        + @"|(?:bitte\s+)?vergleiche\s+(?:bitte\s+)?(?:diesen|den\s+(?:offenen|aktuellen))\s+(?:bewässerungs)?wasserbericht\s+mit\s+dem\s+vorherigen(?:\s+bericht)?)";
    public static bool IsOpenWaterPreviousPair(string question)
        => question.Length <= 240 && Regex.IsMatch(question, OpenWaterPreviousPair + Recommendation + "?" + End, Words);
    const string CourseChoiceLead = @"(?:(?:use|choose|select)\s+(?:course|field)|(?:verwende|wähle)\s+(?:die\s+)?anlage)\s+";
    public const string CourseChoicePattern = @"^\s*(?:use this (?:course|field)|diese anlage verwenden|diesen platz verwenden|"
        + CourseChoiceLead + CourseName + "|" + QuotedCourseName
        + @"|[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12})\s*[.!]?\s*$";
    const string EnglishSavedSubject = "(?:(?:" + EnglishFamily + @")\s+" + EnglishReportName + "|" + EnglishPair + ")";
    const string GermanSavedSubject = @"(?:(?:boden|(?:bewässerungs)?wasser)(?:berichte?|ergebnisse?|analysen?|tests?|proben?)|boden\s*[-–]\s*und\s+(?:bewässerungs)?wasser(?:ergebnisse?|analysen?|tests?))";
    const string GermanSavedTarget = "(?:" + LatestGerman + SavedGerman + "(?:(?:" + GermanFamily + ")" + GermanAdviceResult + "|" + GermanPair
        + ")|" + SavedGerman + GermanSavedSubject + ")";
    const string SavedAdviceCore = "(?:" + EnglishLead + @"(?:" + Latest + @"saved\s+(?:(?:" + EnglishFamily + ")" + EnglishAdviceResult + "|" + EnglishPair
        + @")|saved\s+" + EnglishSavedSubject + ")|" + GermanLead + GermanSavedTarget
        + "|" + GermanReviewQuestionLead + GermanOwner + GermanSavedTarget + GermanReviewQuestionVerb + ")";
    const string SavedAdviceRequestPattern = @"^\s*" + SavedAdviceCore + "(?:" + Course + "?" + Recommendation + "?"
        + "|" + Recommendation + Course + ")" + End;
    const string CourseHeading = @"^\s*(?:(?:(?:for|on|at)\s+(?:the\s+)?)?(?:course|field)|(?:(?:für|auf)\s+(?:(?:die|der)\s+)?)?anlage)\s+"
        + "(?<headingCourse>" + CourseName + @")(?:[ \t]*[,:][ \t]*|[ \t]+)";
    const string CourseHeadingRequest = CourseHeading + "(?<headingInstruction>(?:" + SavedAdviceCore + "|" + SavedPairOverview + ")"
        + Recommendation + "?" + End + ")";
    const string EnglishDeliveryReport = @"(?:(?<openEnglish>this)\s+(?:saved\s+)?(?:(?:irrigation\s+)?water\s+)?report"
        + @"|(?:the|my|our)\s+" + Latest + @"(?:saved\s+)?(?:irrigation\s+)?water\s+report)";
    const string GermanDeliveryReport = @"(?:(?<openGerman>diesem)\s+(?:gespeicherten\s+)?(?:(?:bewässerungs)?wasser)?bericht"
        + @"|dem\s+" + LatestGerman + @"(?:gespeicherten\s+)?(?:bewässerungs)?wasserbericht)";
    const string DeliveryTitle = @"(?:\s+(?:(?:titled|named|called|namens|mit dem Titel)\s+)?(?<deliveryTitle>" + QuotedCourseName + "))?";
    const string DeliveryDate = @"\s*,?\s+(?<deliveryDateBasis>issued|dated|collected|sampled|ausgestellt|datiert|entnommen)"
        + @"(?:\s+(?:on|am)\b)?(?:\s+(?<deliveryDate>(?:(?!\b(?:at|with|bei|mit)\b)[^\r\n;!?]){1,64}?))?(?<deliveryDateEnd>)";
    const string EnglishDeliverySource = "(?:" + EnglishDeliveryReport + DeliveryTitle
        + @"|(?:the|my|our)\s+(?:saved\s+)?(?:irrigation\s+)?water\s+report" + DeliveryTitle + DeliveryDate + ")";
    const string GermanDeliverySource = "(?:" + GermanDeliveryReport + DeliveryTitle
        + @"|dem\s+(?:gespeicherten\s+)?(?:bewässerungs)?wasserbericht" + DeliveryTitle + DeliveryDate + ")";
    const string DeliveryAmount = @"(?<deliveryAmount>(?:(?!\b(?:saved\s+(?:(?:surface|area)\s+)?(?:size|footprint)|gespeichert\w*\s+(?:flächengröße|fläche))\b)[^\r\n;!?]){1,100}?)";
    const string EnglishDeliveryConstituent = @"(?:nitrate(?:[-– ](?:nitrogen|n))?|sodium|chloride)";
    const string GermanDeliveryConstituent = @"(?:nitrat(?:stickstoff|[-– ]n)?|natrium|chlorid)";
    const string EnglishDeliveryList = EnglishDeliveryConstituent + @"(?:(?:,\s*(?:and\s+)?|\s+and\s+)" + EnglishDeliveryConstituent + @"){0,2}";
    const string GermanDeliveryList = GermanDeliveryConstituent + @"(?:(?:,\s*(?:und\s+)?|\s+und\s+)" + GermanDeliveryConstituent + @"){0,2}";
    const string DirectWaterDelivery = @"^\s*(?:(?:(?:please\s+)?(?:calculate|estimate)\s+(?:gross\s+)?irrigation\s+delivery\s+from\s+" + EnglishDeliverySource
        + @"|(?:bitte\s+)?berechne\s+den\s+stoffeintrag\s+aus\s+" + GermanDeliverySource + ")"
        + @"(?:\s+(?:at|bei|with|mit)\s+" + DeliveryAmount + ")?"
        + @"|how\s+much\s+" + EnglishDeliveryList
        + @"\s+(?:would|does)\s+" + DeliveryAmount + @"(?:\s+of\s+irrigation)?\s+(?:deliver|add|apply)\s+(?:from|using)\s+"
        + EnglishDeliverySource
        + @"|wie\s+viel\s+" + GermanDeliveryList
        + @"\s+(?:liefert|bringt)\s+(?:eine\s+)?bewässerung\s+mit\s+" + DeliveryAmount + @"\s+(?:laut|aus)\s+"
        + GermanDeliverySource
        + @"|(?:based\s+on|using|according\s+to)\s+" + EnglishDeliverySource + @"\s*[,:]?\s+how\s+much\s+" + EnglishDeliveryList
        + @"\s+(?:will|would|do)\s+(?:we|I)\s+(?:apply|add|deliver)\s+if\s+(?:we|I)\s+(?:irrigate(?:\s+with)?|apply)\s+" + DeliveryAmount
        + @"|(?:laut|nach)\s+" + GermanDeliverySource + @"\s*[,:]?\s+wie\s+viel\s+" + GermanDeliveryList
        + @"\s+(?:bringen\s+wir|bringe\s+ich)\s+(?:aus|auf)\s*,?\s+wenn\s+(?:wir|ich)\s+(?:mit\s+)?" + DeliveryAmount
        + @"\s+(?:beregne|beregnen|bewässere|bewässern))";

    const string OpenCombinedReport = @"(?:use this (?:report|result) for (?:that|the) combined review|verwende (?:diesen bericht|dieses ergebnis) für (?:die|diese) kombinierte auswertung)";
    public const string OpenCombinedReportPattern = @"^\s*" + OpenCombinedReport + End;
    public static bool UsesOpenCombinedReport(string question) => question.Length <= 120
        && question.IndexOfAny(['\r', '\n']) < 0 && Regex.IsMatch(question, OpenCombinedReportPattern, Words);

    const string CombinedReportChoicePattern = @"^\s*(?:(?:please|bitte)\s+)?(?:use|choose|verwende|wähle)\s+(?<combinedReportPosition>"
        + @"(?:(?:the\s+)?(?:first|second|third|[0-9]{1,3}(?:st|nd|rd|th))\s+report|(?:den\s+)?(?:ersten|zweiten|dritten|[0-9]{1,3}\.)\s+bericht"
        + @"|(?:report|option|bericht|auswahl)\s+(?:(?:number|nummer)\s+)?(?:[0-9]{1,3}|\p{L}{1,20}))"
        + @")\s+(?:for\s+(?:that|the)\s+combined\s+review|für\s+(?:diese|die)\s+kombinierte\s+auswertung)" + End;
    public static Match MatchCombinedReportChoice(string question) => question.Length <= 160
        && question.IndexOfAny(['\r', '\n']) < 0 ? Regex.Match(question, CombinedReportChoicePattern, Words) : Match.Empty;

    const string UseEnglishLab = @"(?:please\s+)?use\s+(?:the\s+)?(?:saved\s+)?";
    const string UseGermanLab = @"(?:bitte\s+)?verwende\s+(?:(?:den|die)\s+)?";
    const string CombinedSupplementPattern = @"^\s*(?<resumeCombined>(?:for\s+that\s+combined\s+review|für\s+diese\s+kombinierte\s+auswertung)(?:\s*[:,]\s*|\s+))?(?:"
        + """(?:(?:please\s+)?use\s+(?:the\s+)?(?:saved\s+)?(?<supplementFamily>soil|(?:irrigation\s+)?water)\s+report|(?:bitte\s+)?verwende\s+(?:den\s+)?(?<supplementGermanFamily>bodenbericht|(?:bewässerungs)?wasserbericht))\s+(?:["„“](?<supplementName>[^"“”\r\n]{1,250})["“”]|(?<supplementId>[0-9a-f-]{36}))"""
        + @"|(?<latestSupplement>(?:please\s+)?use\s+(?:the\s+)?(?:latest|newest)\s+(?:saved\s+)?(?:soil\s+(?:sample|report)|(?<latestSupplementWater>(?:irrigation\s+)?water)\s+report)"
        + @"|(?:bitte\s+)?verwende\s+(?:(?:den|die)\s+)?(?:neuesten?|letzten?)\s+(?:gespeicherten?\s+)?(?:boden(?:probe|bericht)|(?<latestSupplementWaterDe>(?:bewässerungs)?wasserbericht)))"
        + "|(?:(?:" + UseEnglishLab + @"(?:(?:irrigation\s+)?water\s+report|(?<soilSupplement>soil\s+(?:sample|report)))"
        + "|" + UseGermanLab + @"(?:(?:bewässerungs)?wasserbericht|(?<bodenSupplement>boden(?:probe|bericht)))),?\s+"
        + @"(?<supplementDateBasis>issued|collected|sampled|ausgestellt|entnommen)\s+(?:(?:on|am)\s+)?"
        + "|" + UseEnglishLab + @"(?:(?<soilSupplement>soil\s+(?:sample|report))|(?:irrigation\s+)?water\s+sample)\s+from\s+"
        + "|" + UseGermanLab + @"(?:(?<bodenSupplement>boden(?:probe|bericht))|(?:bewässerungs)?wasserprobe)\s+vom\s+"
        + "|" + UseEnglishLab + @"(?:irrigation\s+)?water\s+report\s+(?<supplementDateBasis>dated)\s+)"
        + @"(?<supplementDate>[^;!?\r\n]{1,64}?))" + End;
    const string ThresholdAnalyteName = @"[\p{L}][\p{L}\p{N}_ -]{0,69}?";
    const string ThresholdAnalyteSeparator = @"(?:\s*,\s*(?:(?:and|und)\s+)?|\s+(?:and|und)\s+)";
    const string ThresholdAnalyteList = @"(?=[\p{L}\p{N}_ -]{1,99}(?:,|\s+(?:and|und)\s+))(?<analyteList>[\p{L}][\p{L}\p{N}_, -]{0,99}?)";
    const string EnglishThresholdAnalyte = @"(?:is\s+(?:the\s+)?(?<englishAnalyte>" + ThresholdAnalyteName
        + @")|are\s+(?:the\s+)?" + ThresholdAnalyteList + ")";
    const string GermanThresholdAnalyte = @"(?:(?:liegt|ist)\s+(?:(?:der|die|das)\s+)?(?<germanAnalyte>" + ThresholdAnalyteName
        + @")(?:wert)?|(?:liegen|sind)\s+" + ThresholdAnalyteList + ")";
    const string EnglishPlainThreshold = @"too\s+(?:high|low)";
    const string EnglishThresholdGuideline = @"\s+(?:(?:below|above|within|outside)\s+(?:(?:the|my|our)\s+)?(?:applicable\s+)?(?:soil\s+|(?:irrigation\s+)?water\s+|irrigation\s+)?(?:guideline|target|range|thresholds?|limits?)|"
        + EnglishPlainThreshold + ")"
        + @"(?:\s*,?\s+and\s+what\s+should\s+(?:I|we)\s+check(?:\s+first)?)?";
    const string GermanThresholdGuideline = @"\s+(?:(?:unter|über|innerhalb|außerhalb)\s+(?:(?:dem|des|unserem|unseres)\s+)?(?:richtwert(?:s|es)?|grenzwert(?:s|es)?|zielbereichs?)|zu\s+(?:hoch|niedrig))"
        + @"(?:\s*,?\s+und\s+was\s+soll(?:en)?\s+(?:ich|wir)\s+(?:zuerst\s+)?prüfen)?";
    const string EnglishThresholdReport = @"(?:soil|(?<englishWater>(?:irrigation\s+)?water))\s+(?:report|result|test)";
    const string GermanThresholdReportFamily = @"(?:boden|(?<germanWater>(?:bewässerungs)?wasser))";
    const string EnglishThresholdReadings = @"which\s+(?:readings|results|values)";
    const string GermanThresholdReadings = @"welche\s+(?:messwerte|ergebnisse|werte)";
    const string EnglishOutsideLimits = @"\s+are\s+outside\s+(?:the\s+)?(?:applicable\s+)?(?:guidelines?|range|thresholds?|limits?)";
    const string GermanOutsideLimits = @"\s+liegen\s+außerhalb\s+(?:der\s+)?(?:geltenden\s+)?(?:grenzwerte|richtwerte|zielbereiche)";
    const string ContextualLabThresholdPattern = @"^\s*(?:which\s+of\s+those\s+(?:readings|results|values)" + EnglishOutsideLimits
        + @"|welche\s+dieser\s+(?:messwerte|ergebnisse|werte)" + GermanOutsideLimits
        + @"|(?:please\s+)?(?:show|list)(?:\s+me)?\s+(?:the\s+)?flagged\s+(?:readings|results|values)"
        + @"|zeig(?:e)?(?:\s+mir)?\s+(?:die\s+)?auffälligen\s+(?:messwerte|ergebnisse|werte)"
        + @"|muestra\s+los\s+resultados\s+marcados|affiche\s+les\s+résultats\s+signalés|mostra\s+os\s+resultados\s+assinalados)" + End;
    const string EnglishSoilFertilizer = @"should\s+(?:I|we)\s+(?:apply|add)\s+(?:more\s+)?(?<fertilizerAnalyte>potassium|phosphorus|magnesium)(?:\s+(?:on|to)\s+(?:the|our)\s+greens)?";
    const string GermanSoilFertilizer = @"soll(?:en)?\s+(?:ich|wir)\s+(?:mehr\s+)?(?<fertilizerAnalyte>kalium|phosphor|magnesium)(?:\s+auf\s+(?:den|unseren)\s+grüns)?\s+düngen";
    const string OpenLabThresholdPattern = @"^\s*(?:" + EnglishThresholdAnalyte + @"\s+in\s+this\s+(?:saved\s+)?" + EnglishThresholdReport + EnglishThresholdGuideline
        + "|" + EnglishThresholdAnalyte + @"\s+" + EnglishPlainThreshold + @"\s+in\s+this\s+(?:saved\s+)?" + EnglishThresholdReport
        + "|" + GermanThresholdAnalyte + @"\s+in\s+diesem\s+(?:gespeicherten\s+)?"
        + GermanThresholdReportFamily + @"(?:bericht|ergebnis|test)" + GermanThresholdGuideline
        + "|" + EnglishThresholdReadings + @"\s+in\s+this\s+(?:saved\s+)?" + EnglishThresholdReport + EnglishOutsideLimits
        + "|" + GermanThresholdReadings + @"\s+in\s+diesem\s+(?:gespeicherten\s+)?" + GermanThresholdReportFamily
        + @"(?:bericht|ergebnis|test)" + GermanOutsideLimits
        + "|" + EnglishSoilFertilizer + "|" + GermanSoilFertilizer + ")" + End;
    const string EarlierLabThresholdPattern = @"^\s*(?:(?:based on|using)\s+the\s+(?:earlier|previous)\s+saved\s+" + EnglishThresholdReport
        + @"[ \t]*,?[ \t]+(?:" + EnglishThresholdAnalyte + EnglishThresholdGuideline + "|" + EnglishThresholdReadings + EnglishOutsideLimits + ")"
        + @"|(?:anhand|auf grundlage)\s+des\s+(?:früheren|vorherigen)\s+gespeicherten\s+" + GermanThresholdReportFamily
        + @"(?:berichts|ergebnisses|tests)[ \t]*,?[ \t]+(?:" + GermanThresholdAnalyte + GermanThresholdGuideline
        + "|" + GermanThresholdReadings + GermanOutsideLimits + ")"
        + "|" + EnglishThresholdAnalyte + @"\s+in\s+the\s+(?:earlier|previous)\s+saved\s+" + EnglishThresholdReport + EnglishThresholdGuideline
        + "|" + EnglishThresholdAnalyte + @"\s+" + EnglishPlainThreshold + @"\s+in\s+the\s+(?:earlier|previous)\s+saved\s+" + EnglishThresholdReport
        + "|" + GermanThresholdAnalyte + @"\s+im\s+(?:früheren|vorherigen)\s+gespeicherten\s+" + GermanThresholdReportFamily
        + @"(?:bericht|ergebnis|test)" + GermanThresholdGuideline
        + "|" + EnglishThresholdReadings + @"\s+in\s+the\s+(?:earlier|previous)\s+saved\s+" + EnglishThresholdReport + EnglishOutsideLimits
        + "|" + GermanThresholdReadings + @"\s+im\s+(?:früheren|vorherigen)\s+gespeicherten\s+" + GermanThresholdReportFamily
        + @"(?:bericht|ergebnis|test)" + GermanOutsideLimits
        + @"|(?:based on|using)\s+the\s+(?:earlier|previous)\s+saved\s+soil\s+(?:report|result|test)[ \t]*,?[ \t]+" + EnglishSoilFertilizer
        + @"|(?:anhand|auf grundlage)\s+des\s+(?:früheren|vorherigen)\s+gespeicherten\s+boden(?:berichts|ergebnisses|tests)[ \t]*,?[ \t]+" + GermanSoilFertilizer
        + ")" + End;

    // The browser needs a yes/no match. Only the server's direct delivery reader uses its named groups.
    public static readonly string RequestPattern = SavedAdviceRequestPattern + "|" + CourseHeadingRequest
        + "|" + Regex.Replace(RangedPairLead + "(?:" + Course + "?" + Recommendation + "?|" + Recommendation + Course + ")" + End,
            @"\(\?<\w+>", "(?:")
        + "|" + Regex.Replace(@"^\s*" + WithoutAttachmentSource + "(?:" + LatestSingleLead + @"\s+" + SamplingPeriodPattern + "(?:" + Course + "?" + Recommendation + "?|"
            + Recommendation + Course + ")" + "|" + LatestSingleAdviceFirst + @"(?:\s+" + SamplingPeriodPattern + ")?" + Course + "?"
            + "|" + LatestSingleSourceFirst + @"(?:\s+" + SamplingPeriodPattern + ")?" + SourceFirstQuestion + Course + "?)" + End,
            @"\(\?<\w+>", "(?:")
        + @"|^\s*" + WithoutAttachmentSource + "(?:" + AdviceFirstPair + "|" + SourceFirstPair + ")" + Course + "?" + End
        + @"|^\s*" + WithoutAttachmentSource + SavedPairOverview + "(?:" + Course + "?" + Recommendation + "?|" + Recommendation + Course + ")" + End
        + @"|^\s*" + WithoutAttachmentSource + LatestPairCore + PairGreenSuffix + Course + "?" + End
        + @"|^\s*(?=[^\r\n]*\b(?:(?:my|our)\s+saved|(?:mein\w*|unser\w*)\s+gespeichert\w*)\s+)"
        + Regex.Replace(OwnedAdviceCore, @"\(\?<\w+>", "(?:") + Course + "?" + Recommendation + "?" + End
        + "|" + Regex.Replace(DirectWaterDelivery, @"\(\?<\w+>", "(?:") + Course + "?" + End
        + "|" + Regex.Replace(CombinedSupplementPattern, @"\(\?<\w+>", "(?:") + "|" + OpenCombinedReportPattern
        + "|" + CombinedReportChoicePattern
        + "|" + Regex.Replace(OpenLabThresholdPattern + "|" + EarlierLabThresholdPattern, @"\(\?<\w+>", "(?:")
        + "|" + ContextualLabThresholdPattern
        + "|" + RecentSoilLead + "(?:" + Recommendation + "?" + Course + "?|" + Course + Recommendation + ")" + End
        + "|" + RecentWaterPairLead + RecentWaterTitle + Recommendation + "?" + Course + "?" + End
        + "|" + UntitledRecentWaterLead + "(?:" + Recommendation + "?" + Course + "?|" + Course + Recommendation + ")" + End
        + "|" + OpenWaterPreviousPair + Recommendation + "?" + End
        + "|" + LatestSoilReadinessLead + Course + "?" + End
        + "|" + LatestSoilLimingLead + Course + "?" + End
        + "|" + LatestSoilResamplingLead + Course + "?" + End
        + "|" + LatestWaterResamplingLead + Course + "?" + End
        + "|" + Regex.Replace(LatestSoilFertilizerLead, @"\(\?<\w+>", "(?:") + Course + "?" + End
        + "|" + Regex.Replace(LatestWaterManagementLead, @"\(\?<\w+>", "(?:") + Course + "?" + End;

    public static Match MatchCombinedSupplement(string question) => Regex.Match(question, CombinedSupplementPattern, Words);

    public const string CombinedReportYearQuestion = "What year is that report date? Reply with the year, or say “Report year: 2026” after another question.";
    public const string CombinedReportYearReplyPattern = @"^\s*(?:(?<explicit>report year|berichtsjahr)\s*[:,]\s*)?(?<year>"
        + AssistantCalendarDates.YearValuePattern + ")" + End;
    public static Match MatchCombinedReportYear(string question)
        => question.Length <= 100 ? Regex.Match(question, CombinedReportYearReplyPattern, Words) : Match.Empty;
    public const string SamplingYearQuestion = "Which year should I use for that sampling month?";
    public const string SoilCollectionYearQuestion = "What year was that soil sample collected?";
    public const string SoilCollectionDateQuestion = "What was the full soil collection date, including the year?";
    public const string WaterCollectionYearQuestion = "What year was that water sample collected?";
    public const string WaterCollectionDateQuestion = "What was the full water collection date, including the year?";
    public const string WaterIssueYearQuestion = "What year was that water report issued?";
    public const string WaterIssueDateQuestion = "What was the full water report issue date, including the year?";
    public static IReadOnlyList<string> SavedLabDateQuestions { get; } = [SoilCollectionYearQuestion, SoilCollectionDateQuestion,
        WaterCollectionYearQuestion, WaterCollectionDateQuestion, WaterIssueYearQuestion, WaterIssueDateQuestion];
    public const string SavedLabDatePrefix = @"(?:(?<soil>for that soil sample date|für dieses bodenprobendatum)"
        + @"|(?<water>for that water report date|für dieses wasserberichtsdatum))";
    public const string SoilCollectionRequestPattern = @"^\s*" + WithoutAttachmentSource
        + "(?:" + EnglishLead + @"[^\r\n]{0,80}?\bsoil\s+(?:sample|report|test|result)\s+(?:on|for|from)\s+(?:green|(?:the\s+)?surface)\b"
        + "|" + GermanLead + @"[^\r\n]{0,80}?\bboden(?:probe|test|analyse|ergebnis)\s+(?:auf|für|von)\s+(?:grün|(?:der\s+|die\s+)?(?:spielfläche|fläche))\b)";
    public static bool IsSoilCollectionRequest(string question)
        => question.Length <= 500 && Regex.IsMatch(question, SoilCollectionRequestPattern, Words, TimeSpan.FromMilliseconds(100));
    public const string EnglishSingleWaterReport = @"(?:irrigation\s+)?water\s+(?:report|sample|test|result)";
    public const string GermanSingleWaterReport = @"(?:bewässerungs)?wasser(?:bericht|probe|analyse|ergebnis)";
    public const string WaterReportDateRequestPattern = @"^\s*" + WithoutAttachmentSource
        + "(?:" + EnglishLead + @"(?:saved\s+)?" + EnglishSingleWaterReport
        + @"[ \t][^\r\n]{0,270}?\b(?:issued|dated|collected|sampled)\b"
        + "|" + GermanLead + "(?:" + SavedGerman + ")?" + GermanSingleWaterReport
        + @"[ \t][^\r\n]{0,270}?\b(?:ausgestellt|datiert|entnommen)\b)";
    public static bool IsWaterReportDateRequest(string question)
        => question.Length <= 500 && Regex.IsMatch(question, WaterReportDateRequestPattern, Words, TimeSpan.FromMilliseconds(100));
    public static readonly string SavedLabDateReplyPattern = @"^\s*(?:(?<explicit>" + SavedLabDatePrefix + @")[\s,:–—-]+)?"
        + @"(?<date>(?:(?:year|jahr|in|im jahr)\s+)?" + AssistantCalendarDates.YearValuePattern + @"|"
        + AssistantCalendarDates.DateLiteralPattern + @"|[0-9]{1,4}(?:[./-][0-9]{1,4}){1,2})\s*[.!]?\s*$";
    public static Match MatchSavedLabDate(string question)
        => question.Length <= 110 ? Regex.Match(question, SavedLabDateReplyPattern, Words, TimeSpan.FromMilliseconds(100)) : Match.Empty;
    public const string SamplingYearReplyPattern = @"^\s*(?:(?<explicit>for that sampling month|für diesen probenmonat)[\s,:–—-]+)?(?<year>\d{4})[.!]?\s*$";
    public static Match MatchSamplingYear(string question)
        => question.Length <= 100 ? Regex.Match(question, SamplingYearReplyPattern, Words) : Match.Empty;

    public static (string Tool, IReadOnlyList<string> Analytes, bool FertilizerAdvice)? ReadOpenLabThresholdQuestion(string question)
        => ReadLabThresholdAnalyte(question, OpenLabThresholdPattern);

    public static (string Tool, IReadOnlyList<string> Analytes, bool FertilizerAdvice)? ReadEarlierLabThresholdQuestion(string question)
        => ReadLabThresholdAnalyte(question, EarlierLabThresholdPattern);

    public static string? ReadLatestSoilFertilizerAnalyte(string question)
        => ReadLabThresholdAnalyte(question, LatestSoilFertilizerLead + End)?.Analytes.SingleOrDefault();

    public static bool IsContextualLabThresholdQuestion(string question)
        => question.Length <= 200 && Regex.IsMatch(question, ContextualLabThresholdPattern, Words);

    static (string Tool, IReadOnlyList<string> Analytes, bool FertilizerAdvice)? ReadLabThresholdAnalyte(string question, string pattern)
    {
        if (question.Length > 350 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(question, pattern, Words);
        if (!match.Success) return null;
        var tool = match.Groups["englishWater"].Success || match.Groups["germanWater"].Success ? "water_analysis" : "soil_analysis";
        if (match.Groups["fertilizerAnalyte"] is { Success: true } fertilizer)
            return tool == "soil_analysis" ? (tool, [fertilizer.Value], true) : null;
        if (match.Groups["analyteList"] is { Success: true } list)
        {
            var names = Regex.Split(list.Value, ThresholdAnalyteSeparator, Words).Select(name => name.Trim()).ToArray();
            return names.Length > 1 && names.All(name => name.Length > 0)
                ? (tool, names.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), false) : null;
        }
        var analyte = match.Groups["englishAnalyte"].Success ? match.Groups["englishAnalyte"] : match.Groups["germanAnalyte"];
        return (tool, analyte.Success ? [analyte.Value.Trim()] : [], false);
    }

    public static string? ReadOwnedAdviceFamily(string question)
    {
        if (question.Length > 500 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(question, @"^\s*" + OwnedAdviceCore + Recommendation + "?" + End, Words);
        if (!match.Success) return null;
        return match.Groups["ownedEnglishFamily"].Success ? match.Groups["ownedEnglishFamily"].Value
            : match.Groups["ownedGermanFamily"].Success ? match.Groups["ownedGermanFamily"].Value
            : match.Groups["interleavedGermanFamily"].Success ? match.Groups["interleavedGermanFamily"].Value
            : match.Groups["lookEnglishFamily"].Success ? match.Groups["lookEnglishFamily"].Value
            : match.Groups["lookGermanFamily"].Value;
    }

    public static (string Instruction, string Course)? ReadCourseHeading(string question)
    {
        if (question.Length > 500 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(question, CourseHeadingRequest, Words);
        var name = match.Groups["headingCourse"].Value.Trim().Trim('"', '“', '”', '„').Trim();
        return match.Success && name.Length > 0 ? (match.Groups["headingInstruction"].Value, name) : null;
    }

    public static string? ReadAttachedCombinedSupplement(string question)
    {
        var match = Regex.Match(question,
            @"^\s*(?:(?:please\s+)?use\s+the\s+attached\s+(?<family>soil|water)\s+report\s+for\s+(?:that|the)\s+combined\s+review"
            + @"|(?:bitte\s+)?verwende\s+den\s+angehängten\s+(?<family>boden|wasser)bericht\s+für\s+diese\s+kombinierte\s+auswertung)" + End, Words);
        return match.Groups["family"].Value.ToLowerInvariant() switch
        {
            "soil" or "boden" => "soil",
            "water" or "wasser" => "water",
            _ => null
        };
    }

    public const string IrrigationReplyLead = @"(?:(?:what about|how about|what if we (?:apply|use|irrigate with)|and|und|wie sieht es mit|was ist mit|was wäre mit)\s+)?";
    public const string IrrigationReplyTail = @"(?:\s+(?:instead|then|stattdessen|dann))?";
    const string RepeatCount = @"(?:[0-9]+|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    const string IrrigationRepetition = @"(?:"
        + @"(?:daily|each day|every day|a day|per day)\s+for\s+" + RepeatCount + @"\s+days?"
        + @"|(?:nightly|each night|every night|a night|per night)\s+for\s+" + RepeatCount + @"\s+nights?"
        + @"|(?:weekly|each week|every week|a week|per week)\s+for\s+" + RepeatCount + @"\s+weeks?"
        + @"|(?:täglich|jeden tag|pro tag)\s+für\s+" + RepeatCount + @"\s+tage?"
        + @"|(?:jede nacht|pro nacht)\s+für\s+" + RepeatCount + @"\s+n(?:acht|ächte)"
        + @"|(?:wöchentlich|jede woche|pro woche)\s+für\s+" + RepeatCount + @"\s+wochen?"
        + @"|" + RepeatCount + @"\s*(?:times|mal)"
        + @"|(?:(?<frequency>once|twice)|(?<frequency>[0-9]+|\p{L}+)\s+times)\s+(?:a week|per week|weekly)\s+for\s+" + RepeatCount + @"\s+weeks?"
        + @"|(?<frequency>[0-9]+|\p{L}+)\s*mal\s+(?:pro woche|in der woche|wöchentlich)\s+für\s+" + RepeatCount + @"\s+wochen?)";

    public static readonly string CountedIrrigationRepetition = IrrigationRepetition.Replace(RepeatCount, "(?<count>" + RepeatCount + ")");

    // Client routing only. The API validates the amount and unit against the saved report.
    public static readonly string WaterDeliveryAmountReplyPattern = @"^[ \t]*" + IrrigationReplyLead
        + $@"(?:(?:[<>≤≥~≈]=?\s*)?[+-]?(?:{AgronomyQuantityNumber.FractionPattern}|\d[\d.,'’ \u00a0\u202f]*)|"
        + AssistantSpokenNumbers.CardinalPhrasePattern
        + @"(?:\s+(?:point|komma)(?:\s+(?:" + AssistantSpokenNumbers.DigitPattern + @")){1,6})?\s+)\s*(?:"
        + string.Join("|", AgronomyUnitCatalog.All.Where(unit => unit.Type is UnitTypes.Rain or UnitTypes.Volume)
            .SelectMany(unit => unit.Aliases.Append(unit.Symbol).Append(unit.DisplaySymbol).Append(unit.Name))
            .Concat(AgronomyUnitCatalog.UnqualifiedLiquidUnits).Concat(AgronomyUnitCatalog.UnqualifiedDryCapacityUnits)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(label => label.Length)
            .Select(label => Regex.Replace(label, @"[\s]+", " ").Replace("²", "2").Replace("³", "3"))
            .Select(label => Regex.Escape(label).Replace(@"\ ", @"\s+")
                .Replace("2", @"(?:²|\^?2)").Replace("3", @"(?:³|\^?3)")
                .Replace("US", @"(?:US|U\.S\.)").Replace("UK", @"(?:UK|U\.K\.)")))
        + @")(?:\s+" + Regex.Replace(IrrigationRepetition, @"\(\?<\w+>", "(?:") + ")?" + IrrigationReplyTail + End;

    public static bool IsWaterDeliveryAmountReply(string question)
        => question.Length <= 130 && question.IndexOfAny(['\r', '\n']) < 0 && Regex.IsMatch(question, WaterDeliveryAmountReplyPattern, Words);

    public const string ReferencedWaterDeliveryPattern = @"^[ \t]*(?:(?:for|using|with)\s+(?:that|the\s+(?:earlier|previous))\s+(?:saved\s+)?(?:irrigation\s+)?water\s+(?:report|result|sample|test)|für\s+(?:(?:diesen|den\s+(?:früheren|vorherigen))\s+(?:gespeicherten\s+)?(?:bewässerungs)?wasserbericht|diese\s+wasserprobe))(?:[ \t]*[,:][ \t]*|[ \t]+)(?<detail>\S[^\r\n]*)$";

    public static string? ReadReferencedWaterDeliveryAmount(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0
            && Regex.Match(question, ReferencedWaterDeliveryPattern, Words).Groups["detail"] is { Success: true } detail
            ? detail.Value : null;

    public static bool IsReferencedWaterDeliveryReply(string question)
        => ReadReferencedWaterDeliveryAmount(question) is { } amount && IsWaterDeliveryAmountReply(amount);

    public sealed record WaterDeliveryDate(bool IsCollection, string Literal, int Offset, int Length);
    public sealed record WaterDeliveryCommand(bool OpenReport, string? Title, string Amount, WaterDeliveryDate? Date = null);

    public static WaterDeliveryCommand? ReadDirectWaterDelivery(string question)
    {
        if (question.Length > 500 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(question, DirectWaterDelivery + End, Words);
        if (!match.Success) return null;
        var open = match.Groups["openEnglish"].Success || match.Groups["openGerman"].Success;
        var title = match.Groups["deliveryTitle"];
        if (open && title.Success) return null;
        var basis = match.Groups["deliveryDateBasis"];
        var literal = match.Groups["deliveryDate"];
        var date = basis.Success ? new WaterDeliveryDate(
            basis.Value.ToLowerInvariant() is "collected" or "sampled" or "entnommen", literal.Value,
            literal.Success ? literal.Index : match.Groups["deliveryDateEnd"].Index, literal.Length) : null;
        return new(open, title.Success ? title.Value.Trim('"', '“', '”', '„').Trim() : null, match.Groups["deliveryAmount"].Value.Trim(), date);
    }
    const string OpenResultChoice = @"(?:use this (?:report|result) for that advice|verwende (?:diesen bericht|dieses ergebnis) für diese empfehlung"
        + @"|usa este informe para esa recomendación|utilise ce rapport pour cette recommandation|usa este relatório para essa recomendação)";
    const string LatestSoilForAdviceChoice = @"(?:(?:please )?use (?:the |my )?latest (?:saved )?soil (?:report|result|sample)(?: for that advice)?"
        + @"|verwende (?:die neueste gespeicherte bodenprobe|den neuesten gespeicherten bodenbericht)(?: für diese empfehlung)?"
        + @"|usa el último informe de suelo guardado|utilise le dernier rapport de sol enregistré|usa o relatório de solo guardado mais recente)";
    const string LatestWaterForAdviceChoice = @"(?:(?:please )?use (?:the |my )?latest (?:saved )?(?:irrigation )?water (?:report|result|sample)(?: for that advice)?"
        + @"|verwende (?:den neuesten gespeicherten (?:bewässerungs)?wasserbericht|die neueste gespeicherte wasserprobe)(?: für diese empfehlung)?"
        + @"|usa el último informe de agua guardado|utilise le dernier rapport d’eau enregistré|usa o relatório de água guardado mais recente)";
    public const string ChoicePattern = @"^\s*(?:(?:" + OpenResultChoice + "|" + LatestSoilForAdviceChoice + "|" + LatestWaterForAdviceChoice + @")\s*[.!]?\s*$|(?:for that soil collection|for (?:that|the) latest soil sample|für diese bodenproben|für die neueste bodenprobe"
        + @"|for the dated soil comparison|for (?:that|the) recent soil comparison|für den (?:datierten|jüngsten) bodenvergleich"
        + @"|for (?:that|the) (?:latest|recent|dated) water comparison|für den (?:neuesten|jüngsten|datierten) wasservergleich|for (?:that|the) (?:latest|dated) water report|für den (?:neuesten|datierten) wasserbericht)[\s,:–—-]+\S)";
    public const string WaterBlendReferencePattern = @"^[ \t]*(?:for that water blend|for the (?:earlier|previous) water blend|für diese wassermischung|für die (?:frühere|vorherige) wassermischung)(?:[ \t]*[,:][ \t]*|[ \t]+)(?<detail>\S[^\r\n]*)$";
    public static Match MatchWaterBlendReference(string question) => Regex.Match(question, WaterBlendReferencePattern, Words);
    public const string WaterBlendRequestPattern = @"^[ \t]*(?:(?:please|bitte)[ \t]+)?(?:blend|mix|mische|verschneide)\b"
        + @"(?![^\r\n]*\b(?:attached|uploaded|upload|photo|picture|image|file|pdf|angehängt\w*|beigefügt\w*|hochgeladen\w*|anhang|foto|bild|datei)\b)"
        + @"(?=[^\r\n]*\b(?:water|borehole|(?:bewässerungs)?wasser|brunnen\w*)\b)"
        + @"(?:[^\r\n]*?(?:%|\b(?:per[ \t]*cent|prozent)\b)){2}[^\r\n]*$";
    public static bool IsWaterBlendRequest(string question) => question.Length <= 500 && Regex.IsMatch(question, WaterBlendRequestPattern, Words);
    public static string WaterBlendDateReplyPattern { get; } = @"^[ \t]*(?:(?:use|on|am|vom)[ \t]+)?(?:(?:the|den)[ \t]+)?(?<date>"
        + AssistantCalendarDates.DateLiteralPattern + @"|[0-9]{1,2}\.[0-9]{1,2})[.!]?[ \t]*$|"
        + AssistantCalendarDates.YearReplyPattern;
    public static Match MatchWaterBlendDateReply(string question)
    {
        if (question.Length > 80 || question.IndexOfAny(['\r', '\n']) >= 0) return Match.Empty;
        var earlier = MatchWaterBlendReference(question);
        return Regex.Match(earlier.Success ? earlier.Groups["detail"].Value : question, WaterBlendDateReplyPattern, Words);
    }

    const string ManagementInput = @"(?:(?:the|my|our) )?(?:irrigation(?: schedule)?|fertili[sz](?:ation|er (?:plan|program(?:me)?)))";
    const string ManagementInputGerman = @"(?:(?:die|meine|unsere|den|meinen|unseren) )?(?:bewässerung(?:splan)?|düngung|düngeplan)";
    const string LimingQuestion = @"(?:should (?:i|we) lime(?: (?:the|these|our) (?:putting )?greens)?"
        + @"|should (?:i|we) apply lime(?: to (?:the|these|our) (?:putting )?greens)?"
        + @"|soll(?:en)? (?:ich|wir) (?:die |diese |unsere )?grüns kalken)";
    const string SalinityQuestion = @"(?:(?:can|could|will) (?:(?:this|our) (?:irrigation )?water|the irrigation water) (?:cause|contribute to) salt[- ]?build[- ]?up"
        + @"(?: (?:in|on) (?:the |these |our )?(?:putting )?greens)?"
        + @"|is (?:(?:this|our) (?:irrigation )?water|the irrigation water) too salty(?: for (?:the |these |our )?greens)?"
        + @"|kann (?:dieses|unser|das) (?:bewässerungs)?wasser (?:auf|in) (?:den |unseren )?grüns (?:zu (?:einer )?salzanreicherung führen|salze anreichern)"
        + @"|ist (?:dieses|unser|das) (?:bewässerungs)?wasser zu salzig(?: für (?:die |unsere )?grüns)?)";
    const string EnglishIrrigationWater = @"(?:(?:this|our) (?:irrigation )?water|the irrigation water)";
    const string InfiltrationGreens = @"(?: (?:on|in) (?:the |these |our )?(?:putting )?greens)?";
    const string PoorInfiltration = @"(?:poor|slow|reduced) (?:water )?infiltration" + InfiltrationGreens;
    const string CausingPoorInfiltration = @"(?:causing|contributing to) " + PoorInfiltration;
    const string InfiltrationQuestion = @"(?:(?:can|could|will) " + EnglishIrrigationWater
        + @" (?:(?:reduce|slow|restrict) (?:water )?infiltration" + InfiltrationGreens
        + @"|(?:cause|contribute to) " + PoorInfiltration + "|be " + CausingPoorInfiltration + ")"
        + "|is " + EnglishIrrigationWater + " " + CausingPoorInfiltration
        + @"|(?:kann|könnte) (?:dieses|unser|das) (?:bewässerungs)?wasser"
        + @" (?:(?:die )?infiltration(?: auf (?:den |unseren )?grüns)? (?:verringern|hemmen|verlangsamen)"
        + @"|zu (?:schlechter|langsamer|verringerter) infiltration(?: auf (?:den |unseren )?grüns)? beitragen))";
    const string ResamplingQuestion = @"(?:(?:what|which (?:readings|values|results|parameters|analytes)) (?:should (?:I|we)|would you) (?:re[ -]?(?:sample|test)|sample again|test again)(?: (?:first|next))?"
        + @"|(?:do (?:I|we) need (?:another sample|a (?:follow[ -]?up|repeat) sample|to re[ -]?(?:sample|test))|should (?:I|we) (?:take another sample|re[ -]?(?:sample|test)))(?: before (?:acting|changing anything))?"
        + @"|which (?:readings|values|results|parameters|findings) (?:need|warrant) (?:a )?(?:follow[ -]?up|repeat) (?:sample|test)"
        + @"|(?:was|welche (?:messwerte|parameter|analyten)) soll(?:en)? (?:ich|wir) (?:(?:zuerst|als nächstes) )?(?:erneut|noch einmal) (?:beproben|messen|testen|untersuchen)"
        + @"|(?:brauch(?:e ich|en wir) eine (?:weitere probe|kontrollprobe)|soll(?: ich|en wir) eine (?:weitere probe|kontrollprobe) nehmen))";
    const string LatestPairAdviceSource = "(?:" + LatestEnglishSource + EnglishPair + "|" + LatestGermanSource + GermanPair + ")";
    static readonly Regex LatestPairResampling = new(@"^\s*(?:" + LatestPairAdviceSource + @"(?:[ \t]*,[ \t]*|[ \t]+)" + ResamplingQuestion
        + "|" + ResamplingQuestion + @"\s+" + LatestPairAdviceSource + ")" + End, Words);
    const string IrrigationReadinessQuestion = @"(?:what should (?:i|we) (?:check|verify)(?: first)? before irrigating(?: (?:the |our )?(?:putting )?greens)?"
        + @"|was soll(?:en)? (?:ich|wir) (?:zuerst )?(?:prüfen|überprüfen),? bevor (?:ich|wir) (?:(?:die |unsere )?grüns )?bewässer(?:e|n))";
    const string FertilizerReadinessQuestion = @"(?:what should (?:i|we) (?:check|verify)(?: first)? before fertili[sz]ing(?: (?:the |our )?(?:putting )?greens)?"
        + @"|was soll(?:en)? (?:ich|wir) (?:zuerst )?(?:prüfen|überprüfen),? bevor (?:ich|wir) (?:(?:die |unsere )?grüns )?düng(?:e|en))";
    const string PairReadinessDetail = "(?<detail>" + FertilizerReadinessQuestion + "|" + IrrigationReadinessQuestion + ")";
    static readonly Regex LatestPairReadiness = new(@"^\s*(?:" + LatestPairAdviceSource + AdviceDetailSeparator + PairReadinessDetail
        + "|" + PairReadinessDetail + @"\s+" + LatestPairAdviceSource + ")" + End, Words);
    const string LatestSoilReadinessSource = "(?:" + LatestEnglishSource + @"soil\s+(?:sample|report|test)"
        + "|" + LatestGermanSource + @"boden(?:probe|bericht|analyse))";
    const string LatestSoilReadinessLead = @"^\s*(?:" + LatestSoilReadinessSource + AdviceDetailSeparator + FertilizerReadinessQuestion
        + "|" + FertilizerReadinessQuestion + @"\s+" + LatestSoilReadinessSource + ")";
    const string LatestSoilLimingLead = @"^\s*(?:" + LatestSoilReadinessSource + AdviceDetailSeparator + LimingQuestion
        + "|" + LimingQuestion + @"\s+" + LatestSoilReadinessSource + ")";
    const string LatestSoilResamplingLead = @"^\s*" + WithoutAttachmentSource + "(?:" + LatestSoilReadinessSource + AdviceDetailSeparator + ResamplingQuestion
        + "|" + ResamplingQuestion + @"\s+" + LatestSoilReadinessSource + ")";
    const string SoilFertilizerQuestion = "(?:" + EnglishSoilFertilizer + "|" + GermanSoilFertilizer + ")";
    const string LatestSoilFertilizerLead = @"^\s*(?:" + LatestSoilReadinessSource + AdviceDetailSeparator + SoilFertilizerQuestion
        + "|" + SoilFertilizerQuestion + @"\s+" + LatestSoilReadinessSource + ")";
    const string LatestWaterManagementSource = "(?:" + LatestEnglishSource + @"(?:irrigation\s+)?water" + EnglishAdviceResult
        + "|" + LatestGermanSource + @"(?:bewässerungs)?wasser(?:berichte?s?|proben?|analysen?|ergebnis(?:se|ses)?))";
    const string LatestWaterResamplingLead = @"^\s*" + WithoutAttachmentSource + "(?:" + LatestWaterManagementSource + AdviceDetailSeparator + ResamplingQuestion
        + "|" + ResamplingQuestion + @"\s+" + LatestWaterManagementSource + ")";
    const string WaterManagementDetail = "(?:" + SalinityQuestion + "|" + InfiltrationQuestion + "|" + IrrigationReadinessQuestion + ")";
    const string LatestWaterManagementLead = @"^\s*(?:" + LatestWaterManagementSource + AdviceDetailSeparator + "(?<detail>" + WaterManagementDetail
        + ")|(?<detail>" + WaterManagementDetail + @")\s+" + LatestWaterManagementSource + ")";
    const string ConversationalAdvice = @"(?:(?:(?:do you have|have you got) )?any (?:practical )?(?:advice|recommendations?|suggestions?)"
        + @"|what(?: is|['’]s| are) your (?:advice|recommendations?|suggestions?)|what would you do(?: in my (?:place|position|shoes))?"
        + @"|what(?: is|['’]s) (?:the|my|our) next step|where should we start)"
        + @"(?: (?:based on|given) (?:this|that|these results))?"
        + @"|(?:(?:hast du|haben Sie) (?:einen Rat|eine Empfehlung|(?:irgendwelche )?(?:Empfehlungen|Vorschläge))"
        + @"|was (?:rätst du mir|raten Sie mir|würdest du an meiner Stelle tun|ist der nächste Schritt)|wie (?:soll ich|sollen wir) weiter vorgehen)";
    const string AdviceQuestion = "(?:" + ConversationalAdvice
        + @"|what (?:should (?:I|we) (?:do(?: next)?|(?:do|check|verify) first)|(?:would|do) you (?:recommend|suggest)|would be your recommendation|would you (?:do next|(?:do|check|verify) first))"
        + @"|what (?:are (?:the|my) (?:next )?|next )steps|where should I start"
        + @"|(?:what is|what['’]s) (?:the|my|our) (?:main|biggest|most urgent|top|first) (?:concern|priority)"
        + @"|what (?:should (?:I|we)|would you) (?:prioriti[sz]e|(?:address|tackle|look at) first)"
        + @"|which (?:issue|finding|concern) should (?:I|we) (?:address|tackle|check) first"
        + @"|(?:what are|give me|list) (?:the |my |our )?(?:top )?(?:(?:two|three|four|five|[2-5]) )?(?:main |biggest |most urgent )?(?:priorities|concerns)"
        + @"|what (?:does (?:that|this)|do these(?: results)?) mean(?: in practice| for (?:the )?greens)?|should I change anything|is (?:that|this) a problem"
        + @"|should (?:I|we) (?:change|adjust) " + ManagementInput
        + "|" + LimingQuestion
        + "|" + SalinityQuestion
        + "|" + InfiltrationQuestion
        + "|" + IrrigationReadinessQuestion
        + "|" + FertilizerReadinessQuestion
        + "|" + ResamplingQuestion
        + @"|what should (?:I|we) (?:check|verify|monitor) before (?:changing|adjusting) " + ManagementInput
        + @"|was (?:soll ich (?:(?:jetzt |zuerst )?tun|zuerst (?:prüfen|überprüfen))|würdest du empfehlen|empfiehlst du|empfehlen Sie|wäre (?:deine|ihre) Empfehlung|sind die nächsten Schritte"
        + @"|(?:heißt|bedeutet) das(?: in der Praxis| für die Grüns)?|hat (?:die )?(?:höchste|erste) Priorität|(?:soll(?:en)? (?:ich|wir)|würdest du) (?:priorisieren|zuerst (?:angehen|prüfen|überprüfen)))"
        + @"|soll ich (?:etwas|was) ändern|ist das ein Problem|womit soll ich anfangen"
        + @"|soll(?:en)? (?:ich|wir) " + ManagementInputGerman + @" (?:ändern|anpassen)"
        + @"|was soll(?:en)? (?:ich|wir) (?:prüfen|überwachen),? bevor (?:ich|wir) " + ManagementInputGerman + @" (?:änder(?:e|n)|anpass(?:e|en))"
        + @"|(?:was sind|nenne mir) (?:die |meine |unsere )?(?:(?:zwei|drei|vier|fünf|[2-5]) )?(?:wichtigsten |höchsten )?(?:Prioritäten|Bedenken))";

    const string EnglishSavedReference = "(?:saved )";
    const string GermanSavedReference = "(?:gespeicherten )";
    const string EnglishAdviceFamily = @"soil and (?:irrigation )?water|soil|(?:irrigation )?water|lab";
    const string GermanAdviceFamily = @"boden-? und (?:bewässerungs)?wasser|boden|(?:bewässerungs)?wasser";
    const string DiscussedAdviceReference = @"|(?:based on|given|using|from) the " + EnglishSavedReference
        + @"?(?<family>" + EnglishAdviceFamily + @") (?:results?|reports?|tests?|samples?) "
        + @"(?<earlier>(?:(?:that|which) )?(?:(?:we|you) (?:discussed|reviewed|looked at)|you showed me) (?:earlier|before))"
        + @"|(?:anhand|angesichts|auf (?:Basis|Grundlage)) (?:der|des) " + GermanSavedReference
        + @"?(?<family>" + GermanAdviceFamily + @")(?:analysen?|ergebnis(?:se|ses)?|berichte?s?|tests?|proben?)"
        + @"\s*,?\s+(?<earlier>(?:den|die|das) wir (?:vorhin|zuvor|früher) (?:besprochen|angeschaut|geprüft) haben)";
    const string AdviceReference = @"(?:(?:based on|given|using) (?:those|that|(?<earlier>the (?:previous|earlier))) " + EnglishSavedReference
        + @"?(?:(?<family>" + EnglishAdviceFamily + @") )?(?:results?|reports?|tests?|(?<comparison>comparison))"
        + @"|(?:based on|given|using) (?<family>both) " + EnglishSavedReference + @"?(?:lab )?(?:results|reports|tests)"
        + @"|(?:anhand|angesichts|auf (?:Basis|Grundlage)) (?:dieser|dieses|(?<earlier>(?:der|des) (?:vorherigen|früheren))) " + GermanSavedReference
        + @"?(?:(?<family>" + GermanAdviceFamily + @")\s*(?:analysen?|ergebnis(?:se)?|berichte?s?|tests?|(?<comparison>vergleich(?:e|s)?))|laborergebnis(?:se)?|ergebnis(?:se)?|berichte?s?)"
        + @"|(?:anhand|angesichts|auf (?:Basis|Grundlage)) (?<family>beider) " + GermanSavedReference + @"?(?:labor)?(?:ergebnisse|berichte|analysen)"
        + DiscussedAdviceReference + ")";
    const string AdviceDetailSeparator = @"(?:\s*[,;]\s*|[ \t]+)";
    const string OptionalSentenceEnd = @"\s*[.!?]?\s*";
    // Only explicit saved evidence takes precedence over a currently attached document.
    static readonly string SavedAdviceReference = AdviceReference
        .Replace(EnglishSavedReference + "?", EnglishSavedReference).Replace(GermanSavedReference + "?", GermanSavedReference)
        .Replace("(?<earlier>", "(?:").Replace("(?<family>", "(?:").Replace("(?<comparison>", "(?:");

    const string ComparisonChangesQuestion = @"(?:what\s+(?:changed|has\s+changed)|was\s+hat\s+sich\s+geändert)";
    const string ComparisonPrioritiesQuestion = @"(?:which\s+(?:changes|findings|results)\s+should\s+(?:i|we)\s+(?:act\s+on|check|investigate|prioritize)\s+first"
        + @"|welche\s+(?:änderungen|befunde|ergebnisse)\s+soll(?:ten|te)?\s+(?:ich|wir)\s+zuerst\s+prüfen)";
    const string NewLimitExceptionsQuestion = @"(?:which\s+(?:readings|parameters|results)\s+(?:are\s+(?:now|newly)\s+outside|(?:moved|went)\s+outside)\s+(?:(?:their|the)\s+)?(?:applicable\s+)?limits"
        + @"|welche\s+messwerte\s+liegen\s+(?:jetzt|neu)\s+außerhalb\s+der\s+(?:geltenden\s+)?grenzwerte)";
    const string StillOutsideLimitsQuestion = @"(?:which\s+(?:readings|parameters|results)\s+(?:are\s+still|remain)\s+outside\s+(?:(?:their|the)\s+)?(?:applicable\s+)?limits"
        + @"|welche\s+messwerte\s+liegen\s+(?:noch|weiterhin)\s+außerhalb\s+der\s+(?:geltenden\s+)?grenzwerte)";
    const string ReturnedWithinLimitsQuestion = @"(?:which\s+(?:readings|parameters|results)\s+(?:(?:are\s+back|returned)\s+(?:to|within|inside)\s+(?:(?:their|the)\s+)?(?:applicable\s+)?limits|(?:returned\s+to|are\s+back\s+in)\s+range)"
        + @"|welche\s+messwerte\s+liegen\s+wieder\s+innerhalb\s+der\s+(?:geltenden\s+)?grenzwerte)";
    const string NotComparableQuestion = @"(?:(?:which\s+(?:readings|parameters|results|analytes)\s+(?:(?:could\s+not|couldn['’]t|cannot|can['’]t)\s+be\s+compared|(?:are|were)\s+not\s+comparable)"
        + @"|why\s+(?:(?:couldn['’]t|can['’]t)\s+(?:you|we)|(?:could|can)\s+(?:you|we)\s+not)\s+compare\s+(?:some\s+(?:of\s+the\s+)?|all\s+(?:of\s+)?the\s+)(?:readings|parameters|results))(?:\s*,?\s+and\s+(?:why|what\s+should\s+(?:i|we)\s+check))?"
        + @"|welche\s+(?:messwerte|parameter|ergebnisse)\s+(?:konnten\s+nicht\s+verglichen\s+werden|sind\s+nicht\s+vergleichbar)(?:\s+und\s+warum)?)";
    public const string EarlierComparisonReference = @"(?:(?:for|in|based\s+on|given|using)\s+(?:that|the\s+(?:earlier|previous))\s+(?:saved\s+)?(?:(?<soil>soil)|(?:irrigation[ -]+)?water)\s+comparison"
        + @"|(?:für|in|bei|anhand|angesichts)\s+(?:diesen|diesem|dem|den\s+früheren|dem\s+früheren|des\s+früheren)\s+(?:gespeicherten\s+)?(?:(?<soil>boden)|(?:bewässerungs)?wasser)vergleichs?)";
    public static readonly string BrowserEarlierComparisonReference = EarlierComparisonReference.Replace("(?<soil>", "(?:", StringComparison.Ordinal);
    const string ComparisonParameterLead = @"(?:what about|how about|and|und|wie sieht es mit)\s+(?:the\s+|dem\s+)?";
    const string WaterComparisonParameter = @"(?:(?:water|irrigation water|wasser)\s+)?(?<parameter>chloride?|nitrate?|sodium|natrium|conductivity|leitfähigkeit|alkalinity|alkalinität|ph)";
    const string SoilComparisonAnalyte = @"(?:(?:soil|boden)\s+)?(?<analyte>nitrogen|stickstoff|potassium|kalium|phosphorus|phosphor|magnesium|calcium|kalzium|sulfur|schwefel|iron|eisen|manganese|mangan|zinc|zink|copper|kupfer|boron|bor|sodium|natrium|ph|[\p{L}][\p{L}\p{N} -]{0,79}?(?=\s+in (?:those|the same) samples))(?:\s+in (?:those|the same) samples)?";
    const string ComparisonParameterEnd = @"(?:\s+aus)?\s*[.!?]?\s*\z";
    public const string WaterComparisonParameterPattern = @"\A\s*" + ComparisonParameterLead + WaterComparisonParameter + ComparisonParameterEnd;
    public const string SoilComparisonAnalytePattern = @"\A\s*" + ComparisonParameterLead + SoilComparisonAnalyte + ComparisonParameterEnd;

    static string NamedComparisonQuestion(string detail, string suffix = "") => @"^\s*(?:" + BrowserEarlierComparisonReference
        + @"(?:[ \t]*[,:][ \t]*|[ \t]+)" + detail
        + "|" + detail + @"[ \t]+" + BrowserEarlierComparisonReference + suffix + ")" + OptionalSentenceEnd + "$";

    static readonly Regex ReferencedComparisonChanges = new(NamedComparisonQuestion(ComparisonChangesQuestion), Words);
    static readonly Regex ReferencedComparisonPriorities = new(NamedComparisonQuestion(ComparisonPrioritiesQuestion), Words);
    static readonly Regex ReferencedNewLimitExceptions = new(NamedComparisonQuestion(NewLimitExceptionsQuestion), Words);
    static readonly Regex ReferencedStillOutsideLimits = new(NamedComparisonQuestion(StillOutsideLimitsQuestion), Words);
    static readonly Regex ReferencedReturnedWithinLimits = new(NamedComparisonQuestion(ReturnedWithinLimitsQuestion), Words);
    static readonly Regex ReferencedNotComparable = new(NamedComparisonQuestion(NotComparableQuestion), Words);
    static readonly Regex ReferencedComparisonRecommendation = new(NamedComparisonQuestion(AdviceQuestion), Words);
    static readonly Regex ReferencedComparisonParameter = new(NamedComparisonQuestion(
        "(?:" + ComparisonParameterLead + ")?(?:" + WaterComparisonParameter.Replace("(?<parameter>", "(?:", StringComparison.Ordinal)
        + "|" + SoilComparisonAnalyte.Replace("(?<analyte>", "(?:", StringComparison.Ordinal) + @")(?:[ \t]+aus)?",
        @"(?:[ \t]+aus)?"), Words);

    public static ComparisonReadout? ReadComparisonReadout(string question)
    {
        if (question.Length > 500 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        if (ReferencedComparisonChanges.IsMatch(question)) return ComparisonReadout.Changes;
        if (ReferencedComparisonPriorities.IsMatch(question)) return ComparisonReadout.Priorities;
        if (ReferencedNewLimitExceptions.IsMatch(question)) return ComparisonReadout.NewlyOutsideLimits;
        if (ReferencedStillOutsideLimits.IsMatch(question)) return ComparisonReadout.StillOutsideLimits;
        if (ReferencedNotComparable.IsMatch(question)) return ComparisonReadout.NotComparable;
        return ReferencedReturnedWithinLimits.IsMatch(question) ? ComparisonReadout.ReturnedWithinLimits : null;
    }

    public static ComparisonReadout? ReadShortComparisonReadout(string question)
    {
        if (question.Length > 160 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        bool Matches(string detail) => Regex.IsMatch(question, @"\A\s*" + detail + OptionalSentenceEnd + @"\z", Words);
        if (Matches(ComparisonChangesQuestion)) return ComparisonReadout.Changes;
        if (Matches(ComparisonPrioritiesQuestion)) return ComparisonReadout.Priorities;
        if (Matches(NewLimitExceptionsQuestion)) return ComparisonReadout.NewlyOutsideLimits;
        if (Matches(StillOutsideLimitsQuestion)) return ComparisonReadout.StillOutsideLimits;
        if (Matches(NotComparableQuestion)) return ComparisonReadout.NotComparable;
        return Matches(ReturnedWithinLimitsQuestion) ? ComparisonReadout.ReturnedWithinLimits : null;
    }

    public static bool? IsNamedSoilComparisonFollowUp(string question)
        => question.Length <= 500 && (ReadComparisonReadout(question) is not null || ReferencedComparisonRecommendation.IsMatch(question)
                || ReferencedComparisonParameter.IsMatch(question))
            ? Regex.Match(question, EarlierComparisonReference, Words).Groups["soil"].Success
            : null;

    public static readonly string ReferencedRecommendationPattern = @"^\s*(?:" + SavedAdviceReference + AdviceDetailSeparator
        + @"\s*" + AdviceQuestion + OptionalSentenceEnd + "|" + AdviceQuestion + @"\s*[.!?]?\s+" + SavedAdviceReference + OptionalSentenceEnd + ")$"
        + "|" + ReferencedComparisonChanges + "|" + ReferencedComparisonPriorities + "|" + ReferencedNewLimitExceptions
        + "|" + ReferencedStillOutsideLimits + "|" + ReferencedReturnedWithinLimits + "|" + ReferencedNotComparable
        + "|" + ReferencedComparisonRecommendation + "|" + ReferencedComparisonParameter;

    public const string OpenReportReference = @"(?:(?:based on|from|given|using|looking at|in|for)\s+(?:this|the\s+(?:open|displayed|current))\s+(?:saved\s+)?"
        + @"(?:(?<family>soil|(?:irrigation\s+)?water|lab(?:oratory)?)\s+)?(?:report|result|test)"
        + @"|(?:anhand|aus|in|bei|auf\s+grundlage)\s+(?:diesem|dieses|dieser|dem|des|der)\s+(?:(?:gespeicherten|geöffneten|angezeigten)\s+)?"
        + @"(?:(?<family>boden|(?:bewässerungs)?wasser|labor)[ -]?)?(?:bericht(?:s)?|ergebnis(?:ses)?|test(?:s)?|analyse))";
    // A reference such as “this report” can refer to an attachment. Only explicit
    // saved or displayed evidence takes precedence while an attachment is present.
    public static readonly string OpenReportRecommendationPattern = Regex.Replace(
        @"^\s*(?=[^\r\n]*\b(?:saved|open|displayed|current|gespeicherten|geöffneten|angezeigten)\b)(?:"
        + OpenReportReference + @"(?:[ \t]*[,:][ \t]*|[ \t]+)" + AdviceQuestion
        + "|" + AdviceQuestion + @"\s+" + OpenReportReference + ")" + End, @"\(\?<\w+>", "(?:");
    public static bool ReferencesOpenReportRecommendation(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0 && Regex.IsMatch(question, OpenReportRecommendationPattern, Words);

    public const string RecommendationQuestionPattern = @"^\s*" + AdviceQuestion + OptionalSentenceEnd + "$";
    public const string LimingQuestionPattern = @"^\s*" + LimingQuestion + OptionalSentenceEnd + "$";
    public const string SalinityQuestionPattern = @"^\s*" + SalinityQuestion + OptionalSentenceEnd + "$";
    public const string WaterManagementQuestionPattern = @"^\s*" + WaterManagementDetail + OptionalSentenceEnd + "$";
    public static bool IsLimingQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0 && Regex.IsMatch(question, LimingQuestionPattern, Words);
    public static bool IsSalinityQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0 && Regex.IsMatch(question, SalinityQuestionPattern, Words);
    public static bool IsInfiltrationQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0
            && Regex.IsMatch(question, @"^\s*" + InfiltrationQuestion + OptionalSentenceEnd + "$", Words);
    public static bool IsIrrigationReadinessQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0
            && Regex.IsMatch(question, @"^\s*" + IrrigationReadinessQuestion + OptionalSentenceEnd + "$", Words);
    public static bool IsFertilizerReadinessQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0
            && Regex.IsMatch(question, @"^\s*" + FertilizerReadinessQuestion + OptionalSentenceEnd + "$", Words);
    public static bool IsLatestSoilReadinessQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0
            && Regex.IsMatch(question, LatestSoilReadinessLead + End, Words);
    public static bool IsLatestSoilLimingQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0
            && Regex.IsMatch(question, LatestSoilLimingLead + End, Words);
    public static string? ReadLatestResamplingTool(string question)
    {
        if (question.Length > 500 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        if (Regex.IsMatch(question, LatestSoilResamplingLead + End, Words)) return "soil_analysis";
        return Regex.IsMatch(question, LatestWaterResamplingLead + End, Words) ? "water_analysis" : null;
    }

    public static string? ReadLatestWaterManagementQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0
            && Regex.Match(question, LatestWaterManagementLead + End, Words) is { Success: true } match
                ? match.Groups["detail"].Value : null;

    public static bool IsRecommendationQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0 && Regex.IsMatch(question, RecommendationQuestionPattern, Words);

    public static bool IsResamplingQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0
            && Regex.IsMatch(question, @"\A\s*" + ResamplingQuestion + OptionalSentenceEnd + @"\z", Words);

    public static bool IsLatestPairResamplingQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0 && LatestPairResampling.IsMatch(question);

    public static string? ReadLatestPairReadinessQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0
            && LatestPairReadiness.Match(question) is { Success: true } match ? match.Groups["detail"].Value : null;

    public static bool HasSavedReportEvidence(IReadOnlyList<AssistantLabEvidenceReferenceDto>? evidence)
        => evidence is { Count: > 0 } && evidence.All(report => report.Tool is "soil_analysis" or "water_analysis"
            && report.ResultPubId.GetValueOrDefault() != Guid.Empty && report.FieldPubId != Guid.Empty);

    public static bool ReferencesRecommendationEvidence(string question)
        => question.Length <= 500 && Regex.IsMatch(question, ReferencedRecommendationPattern, Words);

    public static (string Family, bool Earlier, bool Comparison, string Detail)? ReadAdviceReference(string question)
    {
        var source = Regex.Match(question, @"\s+" + AdviceReference + OptionalSentenceEnd + @"\z", Words);
        var detail = source.Success ? question[..source.Index] : question;
        if (!source.Success)
        {
            source = Regex.Match(question, @"\A\s*" + AdviceReference + AdviceDetailSeparator + @"(?<question>[^\r\n]+)\z", Words);
            if (!source.Success) return null;
            detail = source.Groups["question"].Value;
        }
        return (source.Groups["family"].Value, source.Groups["earlier"].Success, source.Groups["comparison"].Success, detail);
    }

    const string ChoiceLabel = @"(?:report|sample|option|bericht|probe|auswahl)";
    const string Ordinal = @"(?:[0-9]{1,3}(?:st|nd|rd|th|\.)|first|second|third|fourth|fifth|sixth|seventh|eighth|ninth|tenth|(?:erste|zweite|dritte|vierte|fünfte|sechste|siebte|achte|neunte|zehnte)[nmrs]?)";
    const string ChoiceVerb = @"(?:(?:please|bitte)\s+)?(?:use|choose|select|take|nimm|wähle|verwende"
        + @"|(?:i['’]ll|let['’]s|i will|let us)\s+(?:go with|use|choose|take)|ich\s+(?:nehme|wähle|verwende))\s+(?:bitte\s+)?";
    const string ChoiceLead = "(?:" + ChoiceVerb + @"|(?:please|bitte)\s+)";
    public const string ChoiceLeadPattern = "^" + ChoiceLead;
    const string ChoicePoliteEnd = @"(?:(?:,\s*|\s+)(?:please|bitte))";
    public const string ChoicePoliteEndPattern = ChoicePoliteEnd + "$";
    public const string WaterReportDateChoicePattern = @"^[ \t]*" + ChoiceLead + @"?(?:(?:the[ \t]+)?(?:one|(?:water[ \t]+)?report|sample)[ \t]+|(?:der|die|den)[ \t]+(?:(?:wasser)?bericht|probe)[ \t]+)?"
        + @"(?<basis>collected|sampled|issued|entnommen|ausgestellt)[ \t]+(?:(?:on|am)[ \t]+)?(?<date>[^;!?\r\n]{1,64}?)"
        + @"(?:[ \t]+(?:at|um)[ \t]+(?<clock>[0-9]{1,2}:[0-9]{2})(?:[ \t]+uhr)?)?" + ChoicePoliteEnd + @"?[ \t]*[.!]?[ \t]*$";
    const string RecentWaterTitleReplyPattern = @"^[ \t]*(?:use\s+(?:the\s+)?(?:report\s+)?title|verwende\s+(?:den\s+)?(?:berichts)?titel)[ \t]*:?[ \t]+"
        + """(?<waterSourceTitle>"[^"\r\n]{1,250}"|[“„][^“”„\r\n]{1,250}[“”]|[^"“”„\r\n;!?]{1,250}?)[ \t]*[.!]?[ \t]*$""";
    const string RecentSoilGreenReplyPattern = @"^[ \t]*(?:(?:use|verwende)[ \t]+)?(?:green|grün)[ \t]+(?<soilGreen>" + GreenHole + @")[.!]?[ \t]*$";
    public static readonly string SoilComparisonMethodReplyPattern = @"^[ \t]*(?:(?:use|verwende)[ \t]+)?"
        + @"(?:(?:method|methode)[ \t]*:?[ \t]+)?(?<soilMethod>" + SoilExtractionMethodPattern + @")[.!]?[ \t]*$";
    public static readonly string ImmediateChoicePattern = @"^\s*(?:" + ChoiceLead + @"?(?:"
        + ChoiceLabel + @"\s+(?:(?:number|nummer)\s+)?(?:[0-9]{1,3}|\p{L}+)|[0-9]{1,3}|(?:(?:the|der|den|das|die)\s+)?" + Ordinal
        + @"(?:\s+(?:one|" + ChoiceLabel + @"))?)" + ChoicePoliteEnd + @"?|[""“„][^""“”„\r\n]{1,250}[""“”])\s*[.!]?\s*$"
        + "|" + WaterReportDateChoicePattern + "|" + RecentWaterTitleReplyPattern + "|" + RecentSoilGreenReplyPattern
        + "|" + SoilComparisonMethodReplyPattern;

    const RegexOptions Words = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    public static string? ReadSoilComparisonMethod(string answer)
    {
        if (answer.Length > 100 || answer.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(answer, SoilComparisonMethodReplyPattern, Words);
        if (!match.Success) return null;
        var name = Regex.Replace(match.Groups["soilMethod"].Value, @"[ \t]+", " ");
        if (Regex.IsMatch(name, "^" + MehlichThreePattern + "$", Words)) return "M3";
        return SoilExtractMethods.All.FirstOrDefault(item => name.Equals(item.Code, StringComparison.OrdinalIgnoreCase)
            || name.Equals(item.Name, StringComparison.OrdinalIgnoreCase))?.Code;
    }
    public static int? ReadRecentSoilGreenReply(string answer)
    {
        if (answer.Length > 100 || answer.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(answer, RecentSoilGreenReplyPattern, Words);
        if (!match.Success) return null;
        var text = match.Groups["soilGreen"].Value;
        var hole = int.TryParse(text, out var digits) ? digits : AssistantSpokenNumbers.ReadCardinalPhrase(text);
        return hole is > 0 and <= 999 ? hole : null;
    }
    public static string? ReadRecentWaterTitleReply(string answer)
    {
        if (answer.Length > 300 || answer.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(answer, RecentWaterTitleReplyPattern, Words);
        return match.Success && match.Groups["waterSourceTitle"].Value.Trim().Trim('"', '“', '”', '„').Trim() is { Length: > 0 } title
            ? title : null;
    }
    public static bool IsRequest(string question) => question.Length <= 500 && Regex.IsMatch(question, RequestPattern, Words);
    public static bool IsRangedPairRequest(string question)
        => question.Length <= 500 && Regex.IsMatch(question, RangedPairLead + Recommendation + "?" + End, Words, TimeSpan.FromMilliseconds(100));
    public static bool ReferencesAttachmentSource(string question) => Regex.IsMatch(question, AttachmentSource, Words);

    public static bool IsPlainPairOverview(string question) => question.Length <= 500 && Regex.IsMatch(question, PlainPairOverview, Words);

    public static string? ReadPairGreenNumber(string question)
    {
        if (question.Length > 500) return null;
        var match = Regex.Match(question, PairGreenLead + "(?<hole>" + PairGreenNumber + ")" + End, Words);
        return match.Success ? match.Groups["hole"].Value : null;
    }
    public static bool IsChoice(string question) => question.Length <= 500 && Regex.IsMatch(question, ChoicePattern, Words);
    public static string? ReadLatestReportForAdviceChoice(string question)
    {
        if (question.Length > 120 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        if (Regex.IsMatch(question, @"^\s*" + LatestSoilForAdviceChoice + @"\s*[.!]?\s*$", Words)) return "soil_analysis";
        return Regex.IsMatch(question, @"^\s*" + LatestWaterForAdviceChoice + @"\s*[.!]?\s*$", Words) ? "water_analysis" : null;
    }
    public static bool IsOpenResultChoice(string question) => question.Length <= 100 && question.IndexOfAny(['\r', '\n']) < 0
        && Regex.IsMatch(question, @"^\s*" + OpenResultChoice + @"\s*[.!]?\s*$", Words);
    public static bool IsCourseChoice(string question) => question.Length <= 130 && question.IndexOfAny(['\r', '\n']) < 0
        && Regex.IsMatch(question, CourseChoicePattern, Words);

    public static string ReadCourseChoiceName(string question)
        => Regex.Replace(question.Trim(), "^" + CourseChoiceLead, "", Words)
            .TrimEnd('.', '!').Trim().Trim('"', '“', '”', '„').Trim();

    // Used only after a lab import asks for a destination and the literal reply did not match.
    public static string? ReadImportCourseReply(string question)
    {
        if (question.Length > 250 || question.IndexOfAny(['\r', '\n', '?', ';']) >= 0) return null;
        var reply = question.Trim().TrimEnd('.', '!').TrimEnd();
        var match = Regex.Match(reply, "^(?:" + ChoiceVerb
            + @"(?:(?:(?:the\s+)?(?:course|field)|(?:die\s+)?anlage|(?:den\s+)?platz)\s+)?"
            + @"|(?:course|field|anlage|platz)\s*:\s*|(?:i\s+meant|ich\s+meinte)\s+)"
            + "(?<course>" + CourseName + ")" + ChoicePoliteEnd + "?$", Words, TimeSpan.FromMilliseconds(100));
        if (match.Success)
        {
            var course = match.Groups["course"].Value;
            if (Regex.IsMatch(course, @"\b(?:this|that|diese[snrm]?|report|analysis|bericht|analyse|attachment|anhang)\b", Words))
                return null;
            return ChoiceName(course);
        }
        return Regex.IsMatch(reply, "^" + QuotedCourseName + "$", Words) ? ChoiceName(reply) : null;
    }
    public static bool IsImmediateChoice(string question, IReadOnlyList<string>? names = null)
    {
        if (question.Length > 500 || question.IndexOfAny(['\r', '\n']) >= 0) return false;
        if (Regex.IsMatch(question, ImmediateChoicePattern, Words)) return true;
        if (names is not { Count: > 0 }) return false;
        var literal = ChoiceName(question);
        var dictated = ChoiceName(WithoutChoicePhrasing(question));
        return names.Any(name => string.Equals(name, literal, StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, dictated, StringComparison.OrdinalIgnoreCase));
    }

    public static string ChoiceName(string text)
        => Regex.Replace(text.Trim().TrimEnd('.', '!').Trim().Trim('"', '“', '”', '„').Trim().TrimEnd('.', '!').Trim(), @"\s+", " ");

    public static string WithoutChoicePhrasing(string text)
        => Regex.Replace(Regex.Replace(text.Trim().TrimEnd('.', '!').Trim(), ChoicePoliteEndPattern, "", Words),
            ChoiceLeadPattern, "", Words);
}
