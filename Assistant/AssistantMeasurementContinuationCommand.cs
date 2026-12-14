using System.Text.RegularExpressions;
using Ams.Shared.Assistant;
using Lib.Enums;
using Lib.Utilities;

namespace AmsRecords.Assistant;

public static class AssistantMeasurementContinuationCommand
{
    public const string Pattern = @"^(?:for (?:that|the (?:earlier|previous)) (?:(?<green>green[ -]speed|stimp(?:meter)?)|(?<cutting>cutting[ -]height)|(?<clipping>clipping[ -]volume)|(?<leaf>leaf[ -]nitrate)) (?:reading|measurement)"
        + @"|für (?:diese|die (?:vorherige|frühere)) (?:(?<greenGerman>Grün(?:schnelligkeit|geschwindigkeit)s[- ]?messung|Stimp(?:wert|(?:meter)?[- \t]+messung))|(?<cuttingGerman>Schnitthöhenmessung)|(?<clippingGerman>Schnittgutmengenmessung|Schnittgutvolumenmessung)|(?<leafGerman>Blattnitrat[- ]?messung)))"
        + @"(?<originalCourse>[ \t]+(?:from the original course|von der ursprünglichen anlage))?(?:[ \t]*[,:]\s*|[ \t]+)(?<target>[^?\r\n]+)$";
    public const string LeafNitrateBasisQuestion = "Did the meter report NO3 or NO3-N?";
    public const string LeafNitrateUnitQuestion = "Was the meter reading in ppm or mg/L?";
    public const string LeafNitrateMeterUnit = @"ppm|mg\s*/\s*l|milligram(?:s|m)?\s+(?:per|pro|je)\s+lit(?:re|er)s?";
    public const string LeafNitrateNitrogenBasis = @"NO[3₃]\s*[-–—−]?\s*N|nitrate[-\s]+nitrogen|nitratstickstoff";
    const string LeafBasis = "(?:" + LeafNitrateNitrogenBasis + "|NO[3₃])";
    const string LeafUnit = "(?:" + LeafNitrateMeterUnit + ")";
    public const string LeafNitrateMeterReplyPattern = @"^\s*(?:(?:it was|as|in|es war|als|in der einheit)\s+)?(?:"
        + LeafBasis + @"(?:\s+(?:in\s+)?" + LeafUnit + ")?|" + LeafUnit + @"(?:\s+(?:(?:as|als)\s+)?" + LeafBasis
        + @")?)(?:,?\s+(?:please|bitte))?[.!]?\s*$";

    public static bool IsLeafNitrateMeterReply(string text) => text.Length <= 200 && text.IndexOfAny(['\r', '\n']) < 0
        && Regex.IsMatch(text, LeafNitrateMeterReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    const string DirectBatchGreen = @"(?:green|grün)[ \t]+(?:\d{1,3}|\p{L}+(?:[- \t]+\p{L}+){0,4})[ \t]+(?:at|bei)[ \t]+";
    const string DirectBatchGreens = @"(?=[ \t]*[:,]?[ \t]*" + DirectBatchGreen
        + @"[^?\r\n]{1,250}?(?:\b(?:and|und)[ \t]+|[;,][ \t]*)" + DirectBatchGreen + ")";
    public const string GreenSpeedReadingLocation = @"(?:on|for|at|auf|für)";
    public const string GreenSpeedTargetQuestion = "Which putting-green surface or hole was measured?";
    public const string GreenSpeedHoleQuestion = "Which single green or hole was measured? Give its exact name or hole number.";
    public const string AreaQualifiedGreenReplyPattern = @"^\s*(?<hole>(?:green|hole|grün|loch)[ \t]+(?:(?:number|nummer)[ \t]+)?(?:[0-9]{1,3}|\p{L}+(?:[- \t]+\p{L}+){0,4}?))[ \t]+"
        + @"(?:in(?: the area| area)?|im bereich|auf der teilfläche)[ \t]+(?<area>[^?;\r\n]{1,120}?)[.!]?\s*$";

    public static Match MatchAreaQualifiedGreenReply(string answer)
        => answer.Length is > 0 and <= 200 && answer.IndexOfAny(['\r', '\n']) < 0
            ? Regex.Match(answer, AreaQualifiedGreenReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) : Match.Empty;
    const string ReadingBeforeBatchGreen = ReportedLengthStart + @"[^?;\r\n]{0,60}?(?<!\p{L})(?:ft|feet|foot|fuß|fuss|m|metres?|meters?)[ \t]+" + GreenSpeedReadingLocation
        + @"[ \t]+(?:green|grün)[ \t]+(?:\d{1,3}|\p{L}+(?:[- \t]+\p{L}+){0,4})";
    const string DirectReadingFirstBatch = @"(?=[ \t]*[:,]?[ \t]*" + ReadingBeforeBatchGreen
        + @"(?:[ \t]*[,;][ \t]*(?:(?:and|und)[ \t]+)?|[ \t]+(?:and|und)[ \t]+)" + ReadingBeforeBatchGreen + ")";
    const string GreenSpeedBatchReferenceLead = @"(?:for those green[ -]speeds|für diese grünschnelligkeiten)\b";
    public const string GreenSpeedBatchReferencePattern = "^" + GreenSpeedBatchReferenceLead;
    public const string GreenSpeedBatchPattern = @"^(?:(?:(?:please )?(?:record|log|enter)|(?:I|we) (?:just )?measured) (?:these )?green[ -]speeds\b"
        + @"|(?:bitte )?(?:erfasse|speichere) (?:diese )?grünschnelligkeiten\b|" + GreenSpeedBatchReferenceLead
        + @"|(?:(?:(?:I|we)[ \t]+)?(?:just[ \t]+)?measured|gerade[ \t]+gemessen)\b(?:" + DirectBatchGreens + "|" + DirectReadingFirstBatch + "))";
    public const string TextCommandPattern = Pattern + "|" + GreenSpeedBatchPattern;
    public const string GreenSpeedBatchUseSelectedCoursePattern = @"^(?:for those green[ -]speeds|für diese grünschnelligkeiten)[,.:\s]+(?:(?:use )?(?:this|the selected) (?:course|field)|(?:diesen|den ausgewählten) platz(?: verwenden)?|(?:diese|die ausgewählte) anlage(?: verwenden)?)[.!]?$";
    public const string GreenSpeedBatchTimeQuestion = "What date and time were these green speeds measured? For example, yesterday at 09:30.";
    public const string GreenSpeedBatchDistanceQuestion = "What distance did you measure for reading {0} ({1})? Include the unit.";
    const string GreenSpeedClockReplyBody = @"(?:(?:today|yesterday|heute|gestern|(?:(?:on|am)\s+)?(?:\d{4}-\d{2}-\d{2}|\d{1,2}\.\d{1,2}\.\d{4}))\s+)?(?:(?:at|um)\s+)?"
        + @"(?:\d{1,2}:\d{2}(?::\d{2})?(?:\s*(?:[ap]\.?m\.?|uhr))?|(?:\d{1,2}|\p{L}{1,20})\s+uhr(?:\s+(?:\d{1,2}|\p{L}{1,30}))?"
        + @"|(?:\d{1,2}|\p{L}{1,20})(?:\s+(?:\d{1,2}|[\p{L}\- ]{1,30}))?\s+[ap]\.?m\.?|noon|midnight|mittag|mitternacht)";
    public const string GreenSpeedBatchClockReplyPattern = @"^\s*" + GreenSpeedClockReplyBody + @"[.!]?\s*$";

    public const string GreenSpeedEnglishLabel = @"(?:green[ -]speed|stimp(?:meter[ \t]+reading)?)";
    public const string GreenSpeedGermanLabel = @"(?:grün(?:geschwindigkeit|schnelligkeit)|green[- ]speed|stimp(?:wert|(?:meter)?[- \t]+messung)?)";
    public const string ReportedGreenSpeedEnglish = @"(?:(?:the|my|our)[ \t]+)?" + GreenSpeedEnglishLabel;
    public const string ReportedGreenSpeedGerman = @"(?:die[ \t]+)?" + GreenSpeedGermanLabel;
    public const string ReportedGreenSpeedEnglishValue = @"(?:was[ \t]+just[ \t]+measured[ \t]+at|(?:just[ \t]+measured[ \t]*,?[ \t]+)?was|is|came in at)";
    public const string ReportedGreenSpeedGermanValue = @"(?:betrug|beträgt|war|ist|lag bei)";
    public const string GreenSpeedTargetFirst = @"(?:green|hole|grün|loch)[ \t]+(?:(?:number|nummer)[ \t]+)?(?:[0-9]{1,3}|\p{L}+)(?:[ \t]*,[ \t]*|[ \t]+)"
        + "(?:" + GreenSpeedEnglishLabel + "|" + GreenSpeedGermanLabel + ")"
        + @"(?:[ \t]*[:,][ \t]*|[ \t]+(?:(?:" + ReportedGreenSpeedEnglishValue + "|" + ReportedGreenSpeedGermanValue + @")[ \t]+)?)";
    public const string GreenSpeedLabelFirst = "(?:" + ReportedGreenSpeedEnglish + "|" + ReportedGreenSpeedGerman + ")"
        + @"[ \t]*[:,][ \t]*(?:green|hole|grün|loch)[ \t]+(?:(?:number|nummer)[ \t]+)?(?:[0-9]{1,3}|\p{L}+)"
        + @"[ \t]*(?<resultSeparator>[:,])[ \t]*";
    public const string GreenSpeedReadingFirstPrefix = "(?:" + ReportedGreenSpeedEnglish + "|" + ReportedGreenSpeedGerman + ")"
        + @"(?:[ \t]*[:,][ \t]*|[ \t]+)";
    public const string StimpmeterReadingFirstPrefix = @"(?:(?:the|my|our)[ \t]+stimpmeter[ \t]+(?:showed|read|gave[ \t]+(?:me|us))"
        + @"|(?:i|we)(?:['’]ve|[ \t]+have)?[ \t]+(?:just[ \t]+)?(?:got|took|taken|recorded)[ \t]+(?:a|the)[ \t]+"
        + @"(?:stimp(?:meter)?|green[ -]speed)[ \t]+(?:reading|measurement)[ \t]+(?:of|at)"
        + @"|(?:das|mein|unser)[ \t]+stimpmeter[ \t]+zeigte(?:[ \t]+(?:mir|uns))?)[ \t]+";
    public const string MeasuredReadingFirstPrefix = @"(?:(?:(?:i|we)[ \t]+)?(?:just[ \t]+)?measured[ \t]*[:,][ \t]*"
        + @"|(?:gerade|soeben)[ \t]+gemessen(?:[ \t]*[:,][ \t]*|[ \t]+))";
    public const string MeasuredEnglishLead = @"(?:(?:i|we)[ \t]+)?(?:just[ \t]+)?measured[ \t]+";
    const string NumberedEnglishGreen = @"(?:green|hole)[ \t]+(?:(?:number[ \t]+|no\.?[ \t]*))?(?:[0-9]{1,3}|\p{L}+)(?![\p{L}\p{N}]|[.,][0-9])";
    public const string MeasuredNumberedGreenResultPrefix = "(?:" + MeasuredEnglishLead + @"(?:the[ \t]+)?" + NumberedEnglishGreen
        + @"[ \t]*[:,][ \t]*|" + NumberedEnglishGreen + @"[ \t]+(?:just[ \t]+)?measured[ \t]+)";
    public const string MeasuredNumberedGreenPrefix = "(?:" + MeasuredNumberedGreenResultPrefix + "|" + MeasuredEnglishLead
        + @"(?:the[ \t]+)?" + NumberedEnglishGreen + @"[ \t]+at[ \t]+)";
    const string NumberedGermanGreen = @"grün[ \t]+(?:(?:nummer[ \t]+|nr\.?[ \t]*))?(?:[0-9]{1,3}|\p{L}+)(?![\p{L}\p{N}]|[.,][0-9])";
    public const string GermanMeasuredNumberedGreenResultPrefix = @"(?:(?:ich[ \t]+habe|wir[ \t]+haben)[ \t]+(?:(?:gerade|soeben)[ \t]+)?"
        + NumberedGermanGreen + @"[ \t]+gemessen[ \t]*[:,][ \t]*|" + NumberedGermanGreen
        + @"[ \t]+(?:(?:gerade|soeben)[ \t]+)?gemessen(?:[ \t]*[:,][ \t]*|[ \t]+))";
    public const string StimpedGreenResultPrefix = @"(?:(?:(?:i|we)[ \t]+)?(?:(?:just|today)[ \t]+)?stimped[ \t]+"
        + NumberedEnglishGreen + @"(?:[ \t]+at[ \t]+|[ \t]*[:,][ \t]*|[.!][ \t]+it[ \t]+(?:was|is)[ \t]+)"
        + @"|(?:(?:ich[ \t]+habe|wir[ \t]+haben)[ \t]+(?:(?:gerade|soeben)[ \t]+)?)?" + NumberedGermanGreen
        + @"[ \t]+(?:(?:gerade|soeben)[ \t]+)?gestimpt(?:[ \t]*[:,][ \t]*|[.!][ \t]+es[ \t]+(?:waren|sind)[ \t]+|[ \t]+))";
    const string UnitlessNumberedGreenResult = "(?:" + MeasuredNumberedGreenResultPrefix + "|" + GermanMeasuredNumberedGreenResultPrefix
        + "|" + StimpedGreenResultPrefix + ")"
        + @"(?:[0-9]{1,3}(?:[.,][0-9]+)?|"
        + AssistantSpokenNumbers.DecimalPhrasePattern + "|" + AssistantSpokenNumbers.CardinalPhrasePattern + @")[ \t]*[.!]?[ \t]*$";
    public const string GreenSpeedRollingPrefix = NumberedEnglishGreen
        + @"[ \t]+(?:(?:just[ \t]+)?rolled|(?:is|was)[ \t]+(?:rolling|running))[ \t]+at[ \t]+";
    public const string GreenSpeedShorthandResultPrefix = "(?:" + NumberedEnglishGreen
        + @"(?:[ \t]+(?:came[ \t]+in[ \t]+at|ran(?:[ \t]+at)?)|['’]s[ \t]+stimp(?:[ \t]+reading)?[ \t]+(?:was|is))"
        + "|" + NumberedGermanGreen + @"[ \t]+hat(?:te)?[ \t]+(?:einen[ \t]+)?stimpwert[ \t]+von)[ \t]+";
    const string LeafSamplingArea = @"(?<leafArea>[\p{L}\d][\p{L}\d \t&'-]{0,119}?)";
    const string LeafSampleLocation = @"(?:(?:on|for|auf)[ \t]+(?:green|hole|grün|loch)[ \t]+(?<leafHole>[0-9]{1,3}|\p{L}+)"
        + @"(?:[ \t]+(?:in[ \t]+area|im[ \t]+bereich)[ \t]+" + LeafSamplingArea + @")?"
        + @"|(?<leafPooled>(?:for[ \t]+(?:a[ \t]+)?pooled[ \t]+(?:area[ \t]+)?sample[ \t]+(?:for|from)"
        + @"|für[ \t]+(?:eine[ \t]+)?(?:sammelprobe|mischprobe)[ \t]+(?:für|aus)))[ \t]+"
        + @"(?:(?:the|dem|der)[ \t]+)?(?:(?:area|bereich)[ \t]+)?" + LeafSamplingArea + ")";
    public const string LeafNitrateEntryPrefix = @"(?:(?:(?:please[ \t]+)?(?:record|log|enter)[ \t]+|" + MeasuredEnglishLead + ")"
        + @"(?:the[ \t]+)?leaf[ -]nitrate|(?:bitte[ \t]+)?erfasse[ \t]+(?:die[ \t]+)?blattnitrat(?:messung)?)"
        + @"[ \t]+" + LeafSampleLocation
        + @"(?:[ \t]*:[ \t]*|[ \t]+(?:was|were|war|waren)[ \t]+"
        + @"|\.[ \t]+(?:(?:the[ \t]+)?(?:meter[ \t]+)?readings?[ \t]+(?:was|were)|(?:die[ \t]+)?messwerte?[ \t]+(?:war|waren))[ \t]+)";
    internal const string CuttingHeightAreaName = @"greens?|tees?|fairways?|grüns?|abschläge|""[^""\r\n?!;]{1,120}""|“[^”\r\n?!;]{1,120}”|„[^“”\r\n?!;]{1,120}[“”]";
    public const string CuttingHeightArea = "(?<area>" + CuttingHeightAreaName + ")";
    public const string CuttingHeightNumericDate = @"(?:[0-9]{4}-[0-9]{2}-[0-9]{2}|[0-9]{1,2}\.[0-9]{1,2}\.[0-9]{4})";
    public const string CuttingHeightReportDate = @"(?:[ \t]+(?:today|yesterday|heute|gestern|(?:(?:on|am)[ \t]+)?"
        + CuttingHeightNumericDate + "))?";
    public static string CuttingHeightCalendarDate { get; } = @"(?:[ \t]+(?:today|yesterday|heute|gestern|"
        + CuttingHeightNumericDate + @"|(?:on|am)[ \t]+" + AssistantCalendarDates.DateLiteralPattern + "))?";
    public const string CuttingHeightDateQuestion = "Which date should I use for the cutting-height reading? Give one full date.";
    public const string FutureMeasurementDate = "Actual measurements cannot be dated in the future.";
    public static string CuttingHeightDateReplyPattern { get; } =
        @"^(?:(?:it was(?: measured)?|we measured it|es war|die messung war)[ \t]+)?(?:(?:on|am)[ \t]+)?(?<date>"
        + AssistantCalendarDates.DateLiteralPattern + @")[.!]?$";
    public static Match MatchCuttingHeightDateReply(string answer)
        => answer.Length is > 0 and <= 80 && answer.IndexOfAny(['\r', '\n']) < 0
            ? Regex.Match(answer, CuttingHeightDateReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) : Match.Empty;
    public static string WithCuttingHeightCalendarDates(string pattern)
        => pattern.Replace(CuttingHeightReportDate, CuttingHeightCalendarDate, StringComparison.Ordinal);
    public const string EnglishCuttingHeightLabel = @"(?:(?:cutting|mowing)[ -]height|height[ \t]+of[ \t]+cut|hoc)";
    public const string EnglishCuttingHeightSetting = @"(?:we|i)[ \t]+(?:just[ \t]+)?(?:changed|set|measured)[ \t]+(?:the[ \t]+)?" + EnglishCuttingHeightLabel;
    const string CuttingHeightLabel = "(?:" + EnglishCuttingHeightLabel + @"|schnitthöhe)";
    const string CuttingHeightAreaQualifier = @"[ \t]+(?:(?:for|of|on|für|auf|der)[ \t]+)?"
        + @"(?:(?:the|die)[ \t]+)?" + CuttingHeightArea;
    public const string CuttingHeightReportPrefix = CuttingHeightLabel + "(?:" + CuttingHeightAreaQualifier + ")?"
        + CuttingHeightReportDate + @"[ \t]*:[ \t]*";
    const string CuttingHeightAreaReportSubject = "(?:(?:(?:the|die)[ \t]+)?" + CuttingHeightLabel + CuttingHeightAreaQualifier
        + @"|(?:(?:the|die)[ \t]+)?" + CuttingHeightArea + @"[ \t]+" + CuttingHeightLabel + ")";
    public const string CuttingHeightAreaReportPrefix = CuttingHeightAreaReportSubject
        + CuttingHeightReportDate + @"(?:[ \t]*[:,][ \t]*|[ \t]+)";
    public const string CuttingHeightDeclaredReportPrefix = CuttingHeightAreaReportSubject + CuttingHeightReportDate
        + @"[ \t]+(?:is(?:[ \t]+now)?|was|beträgt(?:[ \t]+jetzt)?|liegt[ \t]+bei|ist(?:[ \t]+jetzt)?|war)"
        + CuttingHeightReportDate + @"[ \t]+";
    public const string EnglishMowingReportPrefix = @"(?:(?:today|yesterday)[ \t]*,?[ \t]+)?(?:(?:we|i)[ \t]+(?:just[ \t]+)?(?:mowed|cut)"
        + @"|(?:we['’]ve|i['’]ve|(?:we|i)[ \t]+have)[ \t]+(?:just[ \t]+)?(?:mown|mowed|cut))[ \t]+(?:the[ \t]+)?"
        + CuttingHeightArea + CuttingHeightReportDate + @"[ \t]+(?:at|to)[ \t]+";
    public const string GermanMowingReportPrefix = @"(?:wir[ \t]+haben|ich[ \t]+habe)"
        + CuttingHeightReportDate + @"[ \t]+(?:die[ \t]+)?" + CuttingHeightArea + CuttingHeightReportDate + @"[ \t]+auf[ \t]+";
    const string ReportedLengthStart = @"(?:[0-9]|(?:zero|one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|thirteen|fourteen|fifteen|sixteen|seventeen|eighteen|nineteen|twenty|null|eins?|zwei|drei|vier|fünf|sechs|sieben|acht|neun|zehn|elf|zwölf|dreizehn|vierzehn|fünfzehn|sechzehn|siebzehn|achtzehn|neunzehn|zwanzig)\b)";
    static readonly string CourseReplyNumber = @"(?:[0-9]+(?:[.,][0-9]+|(?:[ \t]+[0-9]+)?/[0-9]+)?|"
        + Regex.Replace(AssistantSpokenNumbers.DecimalPhrasePattern, @"\(\?<\w+>", "(?:") + "|"
        + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    static readonly string CourseReplyLength = CourseReplyNumber + @"[ \t]*(?:"
        + string.Join("|", AgronomyUnitCatalog.All.Where(unit => unit.Type == UnitTypes.Length)
            .SelectMany(unit => unit.Aliases.Append(unit.Symbol)).Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(label => label.Length).Select(label => Regex.Escape(label).Replace(@"\ ", @"[ \t]+"))) + ")";
    const string ReportedCourseTimeMarker = @"(?:measured|gemessen)[ \t]+";
    const string CourseReplyGreenPrefix = @"(?:green|hole|grün|loch)[ \t]+(?:(?:number|nummer)[ \t]+)?";
    const string BatchDistanceLead = @"^(?:(?<label>(?:(?:and|und)\s+)?" + CourseReplyGreenPrefix + ")"
        + @"(?<hole>\d{1,3}|\p{L}+(?:[- ]\p{L}+){0,3}?)\s*(?::|,|\b(?:was|is|war|betrug|at|bei)\b)\s*|(?:it was|es waren|das waren)\s+)?";
    // Match the whole answer. A number at the start of another instruction is not a distance.
    public static readonly string GreenSpeedBatchDistancePattern = BatchDistanceLead
        + @"(?<distance>(?=[^?;\r\n]{1,80}$)(?:" + CourseReplyLength
        + @"(?:[ \t]*(?:(?:and|und)[ \t]+)?" + CourseReplyNumber + @"[ \t]*(?:inches|inch|in|zoll))?"
        + "|" + CourseReplyNumber + @"))[.!]?$";

    public static Match MatchBatchDistance(string answer)
        => answer.Length is > 0 and <= 120 && answer.IndexOfAny(['\r', '\n']) < 0
            ? Regex.Match(answer, GreenSpeedBatchDistancePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                TimeSpan.FromMilliseconds(100)) : Match.Empty;
    public static readonly string GreenSpeedCourseReadingReplyPattern = @"^(?<course>[^?;\r\n]{1,100}?)[,;][ \t]+"
        + "(?=" + CourseReplyGreenPrefix + "|" + ReportedLengthStart + "|" + ReportedCourseTimeMarker + ")"
        + "(?:(?<hole>" + CourseReplyGreenPrefix + @"(?:[0-9]{1,3}|" + AssistantSpokenNumbers.CardinalPhrasePattern
        + @"))(?:[,;][ \t]+(?=" + ReportedLengthStart + "|" + ReportedCourseTimeMarker + @")|(?=[.!]?$)))?"
        + @"(?:(?<reading>"
        + CourseReplyLength + @"(?:[ \t]*(?:and[ \t]+|und[ \t]+)?" + CourseReplyLength + @")?)(?=[.!]?$|[,;])|(?=" + ReportedCourseTimeMarker + "))"
        + @"?(?:(?:[,;][ \t]+)?" + ReportedCourseTimeMarker + "(?<time>" + GreenSpeedClockReplyBody + @"))?[.!]?$";

    public static Match MatchGreenSpeedCourseReadingReply(string question)
        => question.Length <= 200 && question.IndexOfAny(['\r', '\n']) < 0
            ? Regex.Match(question, GreenSpeedCourseReadingReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            : Match.Empty;

    public const string SpokenGreenSpeedCourseReplyPattern = @"^(?:(?:(?:it|that) was|(?:i|we) measured it)[ \t]+at"
        + @"|das war auf(?: (?:dem platz|der anlage))?)[ \t]+(?<name>[^?\r\n]{1,100})$";

    public static Match MatchSpokenGreenSpeedCourseReply(string question)
        => question.Length <= 130 && question.IndexOfAny(['?', '\r', '\n']) < 0
            ? Regex.Match(question, SpokenGreenSpeedCourseReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                TimeSpan.FromMilliseconds(100)) : Match.Empty;

    public const string TurfRecordingCommandPattern =
        @"^[ \t]*(?=[^\r\n]*$)(?![^\r\n]*\?)(?![^\r\n]*\b(?:photos?|images?|pictures?|attachments?|attached|charts?|pdf|files?|documents?|reports?|fotos?|bilder?|anhang|angehängt(?:e|en|es)?|diagramm|datei(?:en)?|dokument(?:e|en)?|bericht(?:e)?)\b)"
        + @"(?:(?:(?:i|we)\s+)?(?:just\s+)?measured\s+(?:(?:the\s+)?(?:" + GreenSpeedEnglishLabel + @"|cutting[ -]height)\b|[\p{L}0-9][^\r\n]{0,48}\s+(?:ft|feet|foot|m|metres?|meters?)\s+(?:of\s+green[ -]speed\b|(?:on|for)\s+green\s+[\p{L}0-9]))"
        + @"|(?:my|our|the)\s+(?:just\s+)?measured\s+(?:green[ -]speed|cutting[ -]height)\s+(?:is|was)\b"
        + "|" + ReportedGreenSpeedEnglish + @"[ \t]+(?:on|for)[ \t]+(?:the[ \t]+)?(?:green|hole|surface)[ \t]+[^\r\n;!?]{1,150}?[ \t]+"
        + ReportedGreenSpeedEnglishValue + @"[ \t]+[\p{L}0-9]"
        + "|" + ReportedGreenSpeedEnglish + @"[ \t]+" + ReportedGreenSpeedEnglishValue + @"[ \t]+" + ReportedLengthStart
        + "|" + GreenSpeedTargetFirst + @"[\p{L}0-9]"
        + "|" + GreenSpeedLabelFirst + ReportedLengthStart
        + "|" + GreenSpeedReadingFirstPrefix + @"(?![0-9]{1,2}[ \t]*(?::|[ap]\.?m\.?\b))" + ReportedLengthStart
        + "|" + StimpmeterReadingFirstPrefix + @"(?![0-9]{1,2}[ \t]*(?::|[ap]\.?m\.?\b))" + ReportedLengthStart
        + "|" + MeasuredReadingFirstPrefix + ReadingBeforeBatchGreen
        + "|" + MeasuredNumberedGreenPrefix + ReportedLengthStart
        + @"[\p{L}\p{N}.,/ \t-]{0,40}?(?<!\p{L})(?:ft|feet|foot|m|metres?|meters?)(?![\p{L}\p{N}])"
        + "|" + GermanMeasuredNumberedGreenResultPrefix + ReportedLengthStart
        + @"[\p{L}\p{N}.,/ \t-]{0,40}?(?<!\p{L})(?:ft|feet|foot|fuß|fuss|m|meter)(?![\p{L}\p{N}])"
        + "|" + StimpedGreenResultPrefix + "(?:" + ReportedLengthStart + @"|\p{L}+einhalb\b|anderthalb\b)"
        + @"[\p{L}\p{N}.,/ \t-]{0,40}?(?<!\p{L})(?:ft|feet|foot|fuß|fuss|m|meter|metres?|meters?)(?![\p{L}\p{N}])"
        + "|" + UnitlessNumberedGreenResult
        + "|" + GreenSpeedRollingPrefix + @"(?![0-9]{1,2}[ \t]*(?::|[ap]\.?m\.?\b))" + ReportedLengthStart
        + "|" + GreenSpeedShorthandResultPrefix + ReportedLengthStart
        + @"[\p{L}\p{N}.,/ \t-]{0,40}?(?<!\p{L})(?:ft|feet|foot|fuß|fuss|m|meters?|metres?)(?![\p{L}\p{N}])"
        + "|" + LeafNitrateEntryPrefix + ReportedLengthStart
        + "|(?:" + CuttingHeightReportPrefix + "|" + CuttingHeightAreaReportPrefix + "|" + CuttingHeightDeclaredReportPrefix
        + @")(?:(?:about|around|roughly|approximately|ungefähr|circa|etwa)[ \t]+)?(?:[.,][0-9]|" + ReportedLengthStart + ")"
        + "|" + EnglishMowingReportPrefix + @"[\p{L}0-9.,]"
        + "|" + GermanMowingReportPrefix + @"[^\r\n?!;]{1,60}[ \t]+gemäht\b"
        + "|" + EnglishCuttingHeightSetting + @"\b[^\r\n]*\b(?:to|at|as)\s+[\p{L}0-9]"
        + @"|(?:please\s+)?(?:record|log|enter)\s+(?:the\s+)?(?:measured\s+)?(?:" + GreenSpeedEnglishLabel + @"|cutting[ -]height)\b"
        + @"|(?:ich habe|wir haben)\s+[^\r\n]*(?:" + GreenSpeedGermanLabel
        + @"\b[^\r\n]*\bgemessen|schnitthöhe\b[^\r\n]*\b(?:geändert|gemessen|eingestellt))\b"
        + @"|die\s+(?:gerade\s+)?gemessene\s+(?:grün(?:schnelligkeit|geschwindigkeit)|schnitthöhe)\s+(?:beträgt|ist|war)\b"
        + "|" + ReportedGreenSpeedGerman + @"[ \t]+(?:auf|für)[ \t]+[^\r\n;!?]{1,150}?[ \t]+"
        + ReportedGreenSpeedGermanValue + @"[ \t]+[\p{L}0-9]"
        + "|" + ReportedGreenSpeedGerman + @"[ \t]+" + ReportedGreenSpeedGermanValue + @"[ \t]+" + ReportedLengthStart
        + @"|(?:bitte\s+)?(?:erfasse|speichere)\s+(?:die\s+)?(?:grün(?:schnelligkeit|geschwindigkeit)|schnitthöhe)\b)";

    public static string TurfRecordingCommandWithCalendarDates { get; } = WithCuttingHeightCalendarDates(TurfRecordingCommandPattern);

    public static bool IsTurfRecordingRequest(string question)
        => Regex.IsMatch(question.Trim(), TurfRecordingCommandWithCalendarDates, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool IsGreenSpeedBatch(string question)
        => Regex.IsMatch(question.Trim(), GreenSpeedBatchPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool ReferencesGreenSpeedBatch(string question)
        => Regex.IsMatch(question.Trim(), GreenSpeedBatchReferencePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool UsesSelectedCourseForGreenSpeedBatch(string question)
        => Regex.IsMatch(question.Trim(), GreenSpeedBatchUseSelectedCoursePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static (string Kind, string Target, bool FromOriginalCourse)? Read(string question)
    {
        var match = Regex.Match(question.Trim(), Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var kind = match.Groups["green"].Success || match.Groups["greenGerman"].Success ? AssistantDraftKinds.GreenSpeed
            : match.Groups["clipping"].Success || match.Groups["clippingGerman"].Success ? AssistantDraftKinds.ClippingVolume
            : match.Groups["leaf"].Success || match.Groups["leafGerman"].Success ? AssistantDraftKinds.LeafNitrate
            : AssistantDraftKinds.CuttingHeight;
        return (kind, match.Groups["target"].Value, match.Groups["originalCourse"].Success);
    }
}
