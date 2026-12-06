using System.Text.RegularExpressions;
using Ams.Shared.Assistant;
using Lib.Enums;
using Lib.Lookups;
using Lib.Models;
using Lib.Utilities;

namespace AmsRecords.Assistant;

public static class AssistantSavedLabAdviceCommand
{
    public const string EnglishReviewLead = @"(?:(?:can|could|would)\s+you\s+)?(?:please\s+)?(?:analy[sz]e|interpret|review|take\s+a\s+look\s+at)";
    const string EnglishLead = EnglishReviewLead + @"\s+(?:my|our|the)\s+";
    const string GermanOwner = @"(?:mein(?:e[nrms]?)?|unser(?:e[nrms]?)?|den|die|das)\s+";
    const string GermanLead = @"(?:bitte\s+)?(?:analysiere|prüfe|interpretiere)\s+" + GermanOwner;
    public const string GermanReviewQuestionLead = @"(?:kannst\s+du|können\s+sie|könntest\s+du|könnten\s+sie)\s+(?:bitte\s+)?";
    public const string GermanReviewQuestionVerb = @"\s+(?:bitte\s+)?(?:analysieren|prüfen|interpretieren|auswerten)";
    const string Latest = @"(?:latest|most recent)\s+";
    const string LatestGerman = @"(?:letzte[nrms]?|neueste[nrms]?)\s+";
    const string SavedGerman = @"gespeicherte[nrms]?\s+";
    const string EnglishFamily = @"soil|(?:irrigation\s+)?water";
    const string GermanFamily = @"boden|(?:bewässerungs)?wasser";
    const string EnglishPair = @"soil\s+(?:(?:sample|test|report|result)\s+)?and\s+(?:(?:my|our|the)\s+)?(?:" + Latest + @")?(?:saved\s+)?(?:irrigation\s+)?water\s+(?:reports?|samples?|tests?|results?)";
    const string GermanPair = @"(?:(?:bodenprobe|bodenanalyse)\s+und\s+(?:(?:meinen|unseren|den)\s+)?(?:(?:letzten|neuesten)\s+)?(?:bewässerungs)?wasserbericht|boden\s*[-–]\s*und\s+(?:bewässerungs)?wasser(?:ergebnisse?|analysen?|berichte?|tests?|proben?))";
    public const string Recommendation = @"(?:\s*[,.;?]?\s+(?:and\s+(?:recommend|suggest)\s+(?:the\s+)?next\s+steps|(?:and\s+)?what\s+(?:would\s+(?:you\s+recommend|be\s+your\s+recommendation)|should\s+(?:i|we)\s+do(?:\s+(?:next|first))?)|und\s+empfiehl\s+(?:die\s+)?nächsten\s+schritte|(?:und\s+)?was\s+(?:würdest\s+du\s+empfehlen|wäre\s+(?:deine|ihre)\s+empfehlung|soll(?:en)?\s+(?:ich|wir)\s+(?:(?:jetzt|zuerst)\s+)?tun)))";
    public const string End = @"\s*[.!?]?\s*$";
    const string AttachmentSource = @"\b(?:(?:attached|uploaded)\s+(?:(?:soil|water|lab)\s+)?(?:report|pdf|file|document|image|photo)|(?:angehängt\w*|hochgeladen\w*)\s+(?:bericht|pdf|datei|dokument|bild|foto))\b";
    const string WithoutAttachmentSource = @"(?![^\r\n]*" + AttachmentSource + ")";

    const string AdviceFirstEnglish = AdviceQuestion + @"\s+(?:based on|given|using|from)\s+(?:my|our|the)\s+" + Latest + @"(?:saved\s+)?";
    const string AdviceFirstGerman = AdviceQuestion + @"\s+(?:anhand|angesichts|auf\s+(?:basis|grundlage))\s+(?:mein(?:er|em|es)|unser(?:er|em|es)|der|dem|des)\s+"
        + LatestGerman + "(?:" + SavedGerman + ")?";
    const string EnglishAdviceResult = @"\s+(?:reports?|samples?|tests?|results?)";
    const string GermanAdviceResult = @"(?:berichte?|proben?|analysen?|ergebnis(?:se)?)";
    const string AdviceFirstPair = "(?:" + AdviceFirstEnglish + EnglishPair + "|" + AdviceFirstGerman + GermanPair + ")";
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
        + @"|wie\s+sehen\s+(?:meine|unsere)\s+(?:gespeicherten\s+)?(?<lookGermanFamily>" + GermanFamily + ")"
        + @"(?:werte|ergebnisse|analysen|berichte|proben)\s+aus)";
    const string LatestGermanSingle = LatestGerman + "(?:" + SavedGerman + ")?(?<german>" + GermanFamily + ")" + GermanAdviceResult;
    const string LatestGermanPair = LatestGerman + "(?:" + SavedGerman + ")?" + GermanPair;

    const string LatestSingleLead = "(?:" + EnglishLead + Latest + @"(?:saved\s+)?(?<english>" + EnglishFamily + ")" + EnglishAdviceResult
        + "|" + GermanLead + LatestGermanSingle + "|" + GermanReviewQuestionLead + GermanOwner + LatestGermanSingle + GermanReviewQuestionVerb + ")";
    const string LatestSingleAdviceFirst = "(?:" + AdviceFirstEnglish + "(?<english>" + EnglishFamily + ")" + EnglishAdviceResult
        + "|" + AdviceFirstGerman + "(?<german>" + GermanFamily + ")" + GermanAdviceResult
        + "|" + InterleavedGermanAdvice + LatestGermanSingle + GermanAdviceVerb + ")";
    public const string LatestSinglePattern = @"^\s*(?:" + LatestSingleLead + Recommendation + "?" + "|" + LatestSingleAdviceFirst + ")" + End;
    const string SamplingRange = @"\b(?:(?:sampled|collected|entnommen)\s+)?(?:from|between|during|vom|von|zwischen)\s+(?<start>\d{4}-\d{2}-\d{2})\s+(?:to|through|and|bis|und)\s+(?<end>\d{4}-\d{2}-\d{2})\b";
    static readonly string SamplingMonth = $@"\b(?:(?:sampled|collected|entnommen)\s+)?(?:from|in|during|im|aus(?:\s+dem)?|vom|von)\s+(?<month>{AssistantCalendarDates.MonthNames})\b(?:\s+(?<year>\d{{4}})\b|(?!\s+\d))(?<additional>\s+(?:to|through|and|bis|und|oder|or)\s+(?:{AssistantCalendarDates.MonthNames}|\d{{4}}-\d{{2}}-\d{{2}})\b)?";
    static readonly string SamplingMonthRange = $@"\b(?:from|vom|von)\s+(?<firstMonth>{AssistantCalendarDates.MonthNames})(?:\s+(?<firstYear>\d{{4}}))?\s+(?:to|through|bis)\s+(?<lastMonth>{AssistantCalendarDates.MonthNames})\s+(?<lastYear>\d{{4}})\b(?<additional>\s+(?:to|through|and|bis|und|oder|or)\s+{AssistantCalendarDates.MonthNames}\b)?";
    const string SamplingCalendarYear = @"\b(?:from|in|during|for|im|aus(?:\s+dem)?|von)\s+(?:(?:the\s+)?(?:calendar\s+)?year\s+|(?:jahr|kalenderjahr)\s+)?(?<calendarYear>\d{4})\b(?![-./]\d)(?<additional>\s*(?:[-–—]|\b(?:to|through|and|bis|und|oder|or)\b)\s*\d{4}\b)?";
    public static readonly string SamplingPeriodPattern = $"(?:{SamplingRange}|{SamplingMonthRange}|{SamplingMonth}|{SamplingCalendarYear})";
    public const string LatestPairPattern = @"^\s*(?:(?:" + EnglishLead + Latest + @"(?:saved\s+)?" + EnglishPair
        + "|" + GermanLead + LatestGermanPair + "|" + GermanReviewQuestionLead + GermanOwner + LatestGermanPair + GermanReviewQuestionVerb + ")" + Recommendation + "?"
        + "|" + AdviceFirstPair + ")" + End;

    public const string CourseLead = @"\s+(?:(?:on|at|for)\s+(?:the\s+)?(?:course|field)|(?:auf|für)\s+(?:(?:der|die)\s+)?anlage)\s+";
    const string QuotedCourseName = @"[""“„][^""“”„\r\n]{1,100}[""“”]";
    const string PlainCourseName = @"[\p{L}\p{N}][^""“”„\r\n!?;]{0,99}?";
    const string CourseName = "(?:" + QuotedCourseName + "|" + PlainCourseName + ")";
    const string Course = "(?:" + CourseLead + CourseName + ")";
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
    const string CourseChoiceLead = @"(?:(?:use|choose|select)\s+(?:course|field)|(?:verwende|wähle)\s+(?:die\s+)?anlage)\s+";
    public const string CourseChoicePattern = @"^\s*(?:use this (?:course|field)|diese anlage verwenden|diesen platz verwenden|"
        + CourseChoiceLead + CourseName + "|" + QuotedCourseName
        + @"|[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12})\s*[.!]?\s*$";
    const string EnglishSavedSubject = @"(?:(?:soil|(?:irrigation\s+)?water)\s+(?:reports?|results?|tests?|samples?)|soil\s+and\s+(?:irrigation\s+)?water\s+(?:reports?|results?|tests?|samples?))";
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
    const string CourseHeadingRequest = CourseHeading + "(?<headingInstruction>" + SavedAdviceCore + Recommendation + "?" + End + ")";
    const string EnglishDeliveryReport = @"(?:(?<openEnglish>this)\s+(?:saved\s+)?(?:(?:irrigation\s+)?water\s+)?report"
        + @"|(?:the|my|our)\s+" + Latest + @"(?:saved\s+)?(?:irrigation\s+)?water\s+report)";
    const string GermanDeliveryReport = @"(?:(?<openGerman>diesem)\s+(?:gespeicherten\s+)?(?:(?:bewässerungs)?wasser)?bericht"
        + @"|dem\s+" + LatestGerman + @"(?:gespeicherten\s+)?(?:bewässerungs)?wasserbericht)";
    const string DeliveryTitle = @"(?:\s+(?:(?:titled|named|called|namens|mit dem Titel)\s+)?(?<deliveryTitle>" + QuotedCourseName + "))?";
    const string DeliveryAmount = @"(?<deliveryAmount>(?:(?!\b(?:saved\s+(?:(?:surface|area)\s+)?(?:size|footprint)|gespeichert\w*\s+(?:flächengröße|fläche))\b)[^\r\n;!?]){1,100}?)";
    const string EnglishDeliveryConstituent = @"(?:nitrate(?:[-– ](?:nitrogen|n))?|sodium|chloride)";
    const string GermanDeliveryConstituent = @"(?:nitrat(?:stickstoff|[-– ]n)?|natrium|chlorid)";
    const string DirectWaterDelivery = @"^\s*(?:(?:(?:please\s+)?(?:calculate|estimate)\s+(?:gross\s+)?irrigation\s+delivery\s+from\s+" + EnglishDeliveryReport
        + @"|(?:bitte\s+)?berechne\s+den\s+stoffeintrag\s+aus\s+" + GermanDeliveryReport + ")" + DeliveryTitle
        + @"(?:\s+(?:at|bei|with|mit)\s+" + DeliveryAmount + ")?"
        + @"|how\s+much\s+" + EnglishDeliveryConstituent + @"(?:(?:,\s*(?:and\s+)?|\s+and\s+)" + EnglishDeliveryConstituent + @"){0,2}"
        + @"\s+(?:would|does)\s+" + DeliveryAmount + @"(?:\s+of\s+irrigation)?\s+(?:deliver|add|apply)\s+(?:from|using)\s+"
        + EnglishDeliveryReport + DeliveryTitle
        + @"|wie\s+viel\s+" + GermanDeliveryConstituent + @"(?:(?:,\s*(?:und\s+)?|\s+und\s+)" + GermanDeliveryConstituent + @"){0,2}"
        + @"\s+(?:liefert|bringt)\s+(?:eine\s+)?bewässerung\s+mit\s+" + DeliveryAmount + @"\s+(?:laut|aus)\s+"
        + GermanDeliveryReport + DeliveryTitle + ")";

    const string CombinedSupplementPattern = @"^\s*(?<resumeCombined>(?:for\s+that\s+combined\s+review|für\s+diese\s+kombinierte\s+auswertung)(?:\s*[:,]\s*|\s+))?(?:"
        + """(?:(?:please\s+)?use\s+(?:the\s+)?(?:saved\s+)?(?<supplementFamily>soil|(?:irrigation\s+)?water)\s+report|(?:bitte\s+)?verwende\s+(?:den\s+)?(?<supplementGermanFamily>bodenbericht|(?:bewässerungs)?wasserbericht))\s+(?:["„“](?<supplementName>[^"“”\r\n]{1,250})["“”]|(?<supplementId>[0-9a-f-]{36}))"""
        + @"|(?:(?:please\s+)?use\s+(?:the\s+)?(?:saved\s+)?(?:(?:irrigation\s+)?water\s+report|(?<soilSupplement>soil\s+(?:sample|report)))"
        + @"|(?:bitte\s+)?verwende\s+(?:(?:den|die)\s+)?(?:(?:bewässerungs)?wasserbericht|(?<bodenSupplement>boden(?:probe|bericht)))),?\s+"
        + @"(?<supplementDateBasis>issued|collected|sampled|ausgestellt|entnommen)\s+(?:(?:on|am)\s+)?(?<supplementDate>[^;!?\r\n]{1,64}?))" + End;
    const string EnglishThresholdAnalyte = @"is\s+(?:the\s+)?(?<englishAnalyte>[\p{L}][\p{L}\p{N}_ -]{0,69}?)";
    const string GermanThresholdAnalyte = @"(?:liegt|ist)\s+(?:(?:der|die|das)\s+)?(?<germanAnalyte>[\p{L}][\p{L}\p{N}_ -]{0,69}?)(?:wert)?";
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
        + "|" + Regex.Replace(@"^\s*" + WithoutAttachmentSource + "(?:" + LatestSingleLead + @"\s+" + SamplingPeriodPattern + "(?:" + Course + "?" + Recommendation + "?|"
            + Recommendation + Course + ")" + "|" + LatestSingleAdviceFirst + @"(?:\s+" + SamplingPeriodPattern + ")?" + Course + "?)" + End,
            @"\(\?<\w+>", "(?:")
        + @"|^\s*" + WithoutAttachmentSource + AdviceFirstPair + Course + "?" + End
        + @"|^\s*(?=[^\r\n]*\b(?:(?:my|our)\s+saved|(?:mein\w*|unser\w*)\s+gespeichert\w*)\s+)" + OwnedAdviceCore + Course + "?" + Recommendation + "?" + End
        + "|" + Regex.Replace(DirectWaterDelivery, @"\(\?<\w+>", "(?:") + Course + "?" + End + "|" + CombinedSupplementPattern
        + "|" + Regex.Replace(OpenLabThresholdPattern + "|" + EarlierLabThresholdPattern, @"\(\?<\w+>", "(?:")
        + "|" + RecentSoilLead + "(?:" + Recommendation + "?" + Course + "?|" + Course + Recommendation + ")" + End
        + "|" + RecentWaterPairLead + RecentWaterTitle + Recommendation + "?" + Course + "?" + End
        + "|" + UntitledRecentWaterLead + "(?:" + Recommendation + "?" + Course + "?|" + Course + Recommendation + ")" + End;

    public static Match MatchCombinedSupplement(string question) => Regex.Match(question, CombinedSupplementPattern, Words);

    public const string CombinedReportYearQuestion = "What year is that report date? Reply with the year, or say “Report year: 2026” after another question.";
    public const string CombinedReportYearReplyPattern = @"^\s*(?:(?<explicit>report year|berichtsjahr)\s*[:,]\s*)?(?<year>"
        + AssistantCalendarDates.YearValuePattern + ")" + End;
    public static Match MatchCombinedReportYear(string question)
        => question.Length <= 100 ? Regex.Match(question, CombinedReportYearReplyPattern, Words) : Match.Empty;
    public const string SamplingYearQuestion = "Which year should I use for that sampling month?";
    public const string SamplingYearReplyPattern = @"^\s*(?:(?<explicit>for that sampling month|für diesen probenmonat)[\s,:–—-]+)?(?<year>\d{4})[.!]?\s*$";
    public static Match MatchSamplingYear(string question)
        => question.Length <= 100 ? Regex.Match(question, SamplingYearReplyPattern, Words) : Match.Empty;

    public static (string Tool, string? Analyte, bool FertilizerAdvice)? ReadOpenLabThresholdQuestion(string question)
        => ReadLabThresholdAnalyte(question, OpenLabThresholdPattern);

    public static (string Tool, string? Analyte, bool FertilizerAdvice)? ReadEarlierLabThresholdQuestion(string question)
        => ReadLabThresholdAnalyte(question, EarlierLabThresholdPattern);

    static (string Tool, string? Analyte, bool FertilizerAdvice)? ReadLabThresholdAnalyte(string question, string pattern)
    {
        if (question.Length > 350 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(question, pattern, Words);
        if (!match.Success) return null;
        var tool = match.Groups["englishWater"].Success || match.Groups["germanWater"].Success ? "water_analysis" : "soil_analysis";
        if (match.Groups["fertilizerAnalyte"] is { Success: true } fertilizer)
            return tool == "soil_analysis" ? (tool, fertilizer.Value, true) : null;
        var analyte = match.Groups["englishAnalyte"].Success ? match.Groups["englishAnalyte"] : match.Groups["germanAnalyte"];
        return (tool, analyte.Success ? analyte.Value.Trim() : null, false);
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

    // Client routing only. The API validates the amount and unit against the saved report.
    public static readonly string WaterDeliveryAmountReplyPattern = @"^[ \t]*(?:(?:what about|how about|what if we (?:apply|use)|and|und|wie sieht es mit|was ist mit)\s+)?"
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
        + @")(?:\s+(?:instead|then|stattdessen|dann))?" + End;

    public static bool IsWaterDeliveryAmountReply(string question)
        => question.Length <= 130 && question.IndexOfAny(['\r', '\n']) < 0 && Regex.IsMatch(question, WaterDeliveryAmountReplyPattern, Words);

    public static (bool OpenReport, string? Title, string Amount)? ReadDirectWaterDelivery(string question)
    {
        if (question.Length > 500 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(question, DirectWaterDelivery + End, Words);
        if (!match.Success) return null;
        var open = match.Groups["openEnglish"].Success || match.Groups["openGerman"].Success;
        var title = match.Groups["deliveryTitle"];
        if (open && title.Success) return null;
        return (open, title.Success ? title.Value.Trim('"', '“', '”', '„').Trim() : null, match.Groups["deliveryAmount"].Value.Trim());
    }
    const string OpenResultChoice = @"(?:use this (?:report|result) for that advice|verwende (?:diesen bericht|dieses ergebnis) für diese empfehlung"
        + @"|usa este informe para esa recomendación|utilise ce rapport pour cette recommandation|usa este relatório para essa recomendação)";
    public const string ChoicePattern = @"^\s*(?:" + OpenResultChoice + @"\s*[.!]?\s*$|(?:for that soil collection|for (?:that|the) latest soil sample|für diese bodenproben|für die neueste bodenprobe"
        + @"|for the dated soil comparison|for (?:that|the) recent soil comparison|für den (?:datierten|jüngsten) bodenvergleich"
        + @"|for (?:that|the) (?:latest|recent|dated) water comparison|für den (?:neuesten|jüngsten|datierten) wasservergleich|for (?:that|the) (?:latest|dated) water report|für den (?:neuesten|datierten) wasserbericht)[\s,:–—-]+\S)";
    public const string WaterBlendReferencePattern = @"^[ \t]*(?:for that water blend|for the (?:earlier|previous) water blend|für diese wassermischung|für die (?:frühere|vorherige) wassermischung)(?:[ \t]*[,:][ \t]*|[ \t]+)(?<detail>\S[^\r\n]*)$";
    public static Match MatchWaterBlendReference(string question) => Regex.Match(question, WaterBlendReferencePattern, Words);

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
    const string InfiltrationQuestion = @"(?:(?:can|could|will) (?:(?:this|our) (?:irrigation )?water|the irrigation water)"
        + @" (?:reduce|slow|restrict) (?:water )?infiltration(?: (?:on|in) (?:the |these |our )?(?:putting )?greens)?"
        + @"|(?:kann|könnte) (?:dieses|unser|das) (?:bewässerungs)?wasser (?:die )?infiltration(?: auf (?:den |unseren )?grüns)? (?:verringern|hemmen|verlangsamen))";
    const string AdviceQuestion = @"(?:what (?:should (?:I|we) (?:do(?: next)?|(?:do|check|verify) first)|(?:would|do) you recommend|would be your recommendation|would you (?:do next|(?:do|check|verify) first))"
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
        + @"|what should (?:I|we) (?:check|verify|monitor) before (?:changing|adjusting) " + ManagementInput
        + @"|was (?:soll ich (?:(?:jetzt |zuerst )?tun|zuerst (?:prüfen|überprüfen))|würdest du empfehlen|empfiehlst du|empfehlen Sie|wäre (?:deine|ihre) Empfehlung|sind die nächsten Schritte"
        + @"|(?:heißt|bedeutet) das(?: in der Praxis| für die Grüns)?|hat (?:die )?(?:höchste|erste) Priorität|(?:soll(?:en)? (?:ich|wir)|würdest du) (?:priorisieren|zuerst (?:angehen|prüfen|überprüfen)))"
        + @"|soll ich (?:etwas|was) ändern|ist das ein Problem|womit soll ich anfangen"
        + @"|soll(?:en)? (?:ich|wir) " + ManagementInputGerman + @" (?:ändern|anpassen)"
        + @"|was soll(?:en)? (?:ich|wir) (?:prüfen|überwachen),? bevor (?:ich|wir) " + ManagementInputGerman + @" (?:änder(?:e|n)|anpass(?:e|en))"
        + @"|(?:was sind|nenne mir) (?:die |meine |unsere )?(?:(?:zwei|drei|vier|fünf|[2-5]) )?(?:wichtigsten |höchsten )?(?:Prioritäten|Bedenken))";

    const string EnglishSavedReference = "(?:saved )";
    const string GermanSavedReference = "(?:gespeicherten )";
    const string AdviceReference = @"(?:(?:based on|given|using) (?:those|that|(?<earlier>the (?:previous|earlier))) " + EnglishSavedReference
        + @"?(?:(?<family>soil and (?:irrigation )?water|soil|(?:irrigation )?water|lab) )?(?:results?|reports?|tests?|(?<comparison>comparison))"
        + @"|(?:based on|given|using) (?<family>both) " + EnglishSavedReference + @"?(?:lab )?(?:results|reports|tests)"
        + @"|(?:anhand|angesichts|auf (?:Basis|Grundlage)) (?:dieser|dieses|(?<earlier>(?:der|des) (?:vorherigen|früheren))) " + GermanSavedReference
        + @"?(?:(?<family>boden-? und (?:bewässerungs)?wasser|boden|(?:bewässerungs)?wasser)\s*(?:analysen?|ergebnis(?:se)?|berichte?s?|tests?|(?<comparison>vergleich(?:e|s)?))|laborergebnis(?:se)?|ergebnis(?:se)?|berichte?s?)"
        + @"|(?:anhand|angesichts|auf (?:Basis|Grundlage)) (?<family>beider) " + GermanSavedReference + @"?(?:labor)?(?:ergebnisse|berichte|analysen))";
    const string AdviceDetailSeparator = @"(?:\s*[,;]\s*|[ \t]+)";
    const string OptionalSentenceEnd = @"\s*[.!?]?\s*";
    // Only explicit saved evidence takes precedence over a currently attached document.
    static readonly string SavedAdviceReference = AdviceReference
        .Replace(EnglishSavedReference + "?", EnglishSavedReference).Replace(GermanSavedReference + "?", GermanSavedReference)
        .Replace("(?<earlier>", "(?:").Replace("(?<family>", "(?:").Replace("(?<comparison>", "(?:");

    public static readonly string ReferencedRecommendationPattern = @"^\s*(?:" + SavedAdviceReference + AdviceDetailSeparator
        + @"\s*" + AdviceQuestion + OptionalSentenceEnd + "|" + AdviceQuestion + @"\s*[.!?]?\s+" + SavedAdviceReference + OptionalSentenceEnd + ")$";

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
    public const string WaterManagementQuestionPattern = @"^\s*(?:" + SalinityQuestion + "|" + InfiltrationQuestion + ")" + OptionalSentenceEnd + "$";
    public static bool IsLimingQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0 && Regex.IsMatch(question, LimingQuestionPattern, Words);
    public static bool IsSalinityQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0 && Regex.IsMatch(question, SalinityQuestionPattern, Words);
    public static bool IsInfiltrationQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0
            && Regex.IsMatch(question, @"^\s*" + InfiltrationQuestion + OptionalSentenceEnd + "$", Words);

    public static bool IsRecommendationQuestion(string question)
        => question.Length <= 500 && question.IndexOfAny(['\r', '\n']) < 0 && Regex.IsMatch(question, RecommendationQuestionPattern, Words);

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
    const string ChoiceVerb = @"(?:(?:please|bitte)\s+)?(?:use|choose|select|take|nimm|wähle|verwende)\s+(?:bitte\s+)?";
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
        + @"(?:(?:method|methode)[ \t]*:?[ \t]+)?(?<soilMethod>" + MehlichThreePattern + "|"
        + string.Join("|", SoilExtractMethods.All.SelectMany(item => new[] { item.Code, item.Name })
            .Distinct(StringComparer.OrdinalIgnoreCase).Select(name => Regex.Escape(name).Replace(@"\ ", @"[ \t]+"))) + @")[.!]?[ \t]*$";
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
    public static bool ReferencesAttachmentSource(string question) => Regex.IsMatch(question, AttachmentSource, Words);
    public static bool IsChoice(string question) => question.Length <= 500 && Regex.IsMatch(question, ChoicePattern, Words);
    public static bool IsOpenResultChoice(string question) => question.Length <= 100 && question.IndexOfAny(['\r', '\n']) < 0
        && Regex.IsMatch(question, @"^\s*" + OpenResultChoice + @"\s*[.!]?\s*$", Words);
    public static bool IsCourseChoice(string question) => question.Length <= 130 && question.IndexOfAny(['\r', '\n']) < 0
        && Regex.IsMatch(question, CourseChoicePattern, Words);

    public static string ReadCourseChoiceName(string question)
        => Regex.Replace(question.Trim(), "^" + CourseChoiceLead, "", Words)
            .TrimEnd('.', '!').Trim().Trim('"', '“', '”', '„').Trim();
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
