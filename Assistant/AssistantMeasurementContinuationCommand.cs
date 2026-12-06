using System.Text.RegularExpressions;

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
    public const string GreenSpeedBatchClockReplyPattern = @"^\s*(?:(?:today|yesterday|heute|gestern|(?:(?:on|am)\s+)?(?:\d{4}-\d{2}-\d{2}|\d{1,2}\.\d{1,2}\.\d{4}))\s+)?(?:(?:at|um)\s+)?"
        + @"(?:\d{1,2}:\d{2}(?::\d{2})?(?:\s*(?:[ap]\.?m\.?|uhr))?|(?:\d{1,2}|\p{L}{1,20})\s+uhr(?:\s+(?:\d{1,2}|\p{L}{1,30}))?"
        + @"|(?:\d{1,2}|\p{L}{1,20})(?:\s+(?:\d{1,2}|[\p{L}\- ]{1,30}))?\s+[ap]\.?m\.?|noon|midnight|mittag|mitternacht)[.!]?\s*$";

    public const string GreenSpeedEnglishLabel = @"(?:green[ -]speed|stimp(?:meter[ \t]+reading)?)";
    public const string GreenSpeedGermanLabel = @"(?:grün(?:geschwindigkeit|schnelligkeit)|stimp(?:wert|(?:meter)?[- \t]+messung)?)";
    public const string ReportedGreenSpeedEnglish = @"(?:(?:the|my|our)[ \t]+)?" + GreenSpeedEnglishLabel;
    public const string ReportedGreenSpeedGerman = @"(?:die[ \t]+)?" + GreenSpeedGermanLabel;
    public const string ReportedGreenSpeedEnglishValue = @"(?:was|is|came in at)";
    public const string ReportedGreenSpeedGermanValue = @"(?:betrug|beträgt|war|ist|lag bei)";
    public const string GreenSpeedTargetFirst = @"(?:green|hole|grün|loch)[ \t]+(?:(?:number|nummer)[ \t]+)?(?:[0-9]{1,3}|\p{L}+)(?:[ \t]*,[ \t]*|[ \t]+)"
        + "(?:" + GreenSpeedEnglishLabel + "|" + GreenSpeedGermanLabel + ")"
        + @"(?:[ \t]*[:,][ \t]*|[ \t]+(?:(?:" + ReportedGreenSpeedEnglishValue + "|" + ReportedGreenSpeedGermanValue + @")[ \t]+)?)";
    public const string GreenSpeedLabelFirst = "(?:" + ReportedGreenSpeedEnglish + "|" + ReportedGreenSpeedGerman + ")"
        + @"[ \t]*[:,][ \t]*(?:green|hole|grün|loch)[ \t]+(?:(?:number|nummer)[ \t]+)?(?:[0-9]{1,3}|\p{L}+)"
        + @"[ \t]*(?<resultSeparator>[:,])[ \t]*";
    public const string GreenSpeedReadingFirstPrefix = "(?:" + ReportedGreenSpeedEnglish + "|" + ReportedGreenSpeedGerman + ")"
        + @"[ \t]*[:,][ \t]*";
    public const string MeasuredEnglishLead = @"(?:(?:i|we)[ \t]+)?(?:just[ \t]+)?measured[ \t]+";
    const string NumberedEnglishGreen = @"(?:green|hole)[ \t]+(?:(?:number[ \t]+|no\.?[ \t]*))?(?:[0-9]{1,3}|\p{L}+)(?![\p{L}\p{N}]|[.,][0-9])";
    public const string MeasuredNumberedGreenPrefix = "(?:" + MeasuredEnglishLead + @"(?:the[ \t]+)?" + NumberedEnglishGreen
        + @"(?:[ \t]+at[ \t]+|[ \t]*[:,][ \t]*)|" + NumberedEnglishGreen + @"[ \t]+(?:just[ \t]+)?measured[ \t]+)";
    public const string GreenSpeedRollingPrefix = NumberedEnglishGreen
        + @"[ \t]+(?:(?:just[ \t]+)?rolled|(?:is|was)[ \t]+rolling)[ \t]+at[ \t]+";
    public const string LeafNitrateEntryPrefix = @"(?:(?:(?:please[ \t]+)?(?:record|log|enter)[ \t]+|" + MeasuredEnglishLead + ")"
        + @"(?:the[ \t]+)?leaf[ -]nitrate[ \t]+(?:on|for)[ \t]+(?:green|hole)"
        + @"|(?:bitte[ \t]+)?erfasse[ \t]+(?:die[ \t]+)?blattnitrat(?:messung)?[ \t]+auf[ \t]+(?:grün|loch))"
        + @"[ \t]+(?<leafHole>[0-9]{1,3}|\p{L}+)[ \t]*:[ \t]*";
    internal const string CuttingHeightAreaName = @"greens?|tees?|fairways?|grüns?|abschläge|""[^""\r\n?!;]{1,120}""|“[^”\r\n?!;]{1,120}”|„[^“”\r\n?!;]{1,120}[“”]";
    public const string CuttingHeightArea = "(?<area>" + CuttingHeightAreaName + ")";
    public const string CuttingHeightReportDate = @"(?:[ \t]+(?:today|yesterday|heute|gestern|(?:(?:on|am)[ \t]+)?(?:[0-9]{4}-[0-9]{2}-[0-9]{2}|[0-9]{1,2}\.[0-9]{1,2}\.[0-9]{4})))?";
    public const string CuttingHeightReportPrefix = @"(?:cutting[ -]height|schnitthöhe)(?:[ \t]+(?:(?:for|of|on|für|auf|der)[ \t]+)?"
        + @"(?:(?:the|die)[ \t]+)?" + CuttingHeightArea + ")?" + CuttingHeightReportDate + @"[ \t]*:[ \t]*";
    public const string EnglishMowingReportPrefix = @"(?:we|i)[ \t]+(?:just[ \t]+)?mowed[ \t]+(?:the[ \t]+)?"
        + CuttingHeightArea + CuttingHeightReportDate + @"[ \t]+at[ \t]+";
    public const string GermanMowingReportPrefix = @"(?:wir[ \t]+haben|ich[ \t]+habe)"
        + CuttingHeightReportDate + @"[ \t]+(?:die[ \t]+)?" + CuttingHeightArea + CuttingHeightReportDate + @"[ \t]+auf[ \t]+";
    const string ReportedLengthStart = @"(?:[0-9]|(?:zero|one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|thirteen|fourteen|fifteen|sixteen|seventeen|eighteen|nineteen|twenty|null|eins?|zwei|drei|vier|fünf|sechs|sieben|acht|neun|zehn|elf|zwölf|dreizehn|vierzehn|fünfzehn|sechzehn|siebzehn|achtzehn|neunzehn|zwanzig)\b)";

    public const string TurfRecordingCommandPattern =
        @"^[ \t]*(?=[^\r\n]*$)(?![^\r\n]*\?)(?![^\r\n]*\b(?:photos?|images?|pictures?|attachments?|attached|charts?|pdf|files?|documents?|reports?|fotos?|bilder?|anhang|angehängt(?:e|en|es)?|diagramm|datei(?:en)?|dokument(?:e|en)?|bericht(?:e)?)\b)"
        + @"(?:(?:(?:i|we)\s+)?(?:just\s+)?measured\s+(?:(?:the\s+)?(?:" + GreenSpeedEnglishLabel + @"|cutting[ -]height)\b|[\p{L}0-9][^\r\n]{0,48}\s+(?:ft|feet|foot|m|metres?|meters?)\s+(?:of\s+green[ -]speed\b|(?:on|for)\s+green\s+[\p{L}0-9]))"
        + @"|(?:my|our|the)\s+(?:just\s+)?measured\s+(?:green[ -]speed|cutting[ -]height)\s+(?:is|was)\b"
        + "|" + ReportedGreenSpeedEnglish + @"[ \t]+(?:on|for)[ \t]+(?:the[ \t]+)?(?:green|hole|surface)[ \t]+[^\r\n;!?]{1,150}?[ \t]+"
        + ReportedGreenSpeedEnglishValue + @"[ \t]+[\p{L}0-9]"
        + "|" + ReportedGreenSpeedEnglish + @"[ \t]+" + ReportedGreenSpeedEnglishValue + @"[ \t]+" + ReportedLengthStart
        + "|" + GreenSpeedTargetFirst + @"[\p{L}0-9]"
        + "|" + GreenSpeedLabelFirst + ReportedLengthStart
        + "|" + GreenSpeedReadingFirstPrefix + ReportedLengthStart
        + "|" + MeasuredNumberedGreenPrefix + ReportedLengthStart
        + @"[\p{L}\p{N}.,/ \t-]{0,40}?(?<!\p{L})(?:ft|feet|foot|m|metres?|meters?)(?![\p{L}\p{N}])"
        + "|" + GreenSpeedRollingPrefix + @"(?![0-9]{1,2}[ \t]*(?::|[ap]\.?m\.?\b))" + ReportedLengthStart
        + "|" + LeafNitrateEntryPrefix + ReportedLengthStart
        + "|" + CuttingHeightReportPrefix + @"(?:(?:about|around|roughly|approximately|ungefähr|circa|etwa)[ \t]+)?(?:[.,][0-9]|" + ReportedLengthStart + ")"
        + "|" + EnglishMowingReportPrefix + @"[\p{L}0-9.,]"
        + "|" + GermanMowingReportPrefix + @"[^\r\n?!;]{1,60}[ \t]+gemäht\b"
        + @"|(?:i|we)\s+(?:just\s+)?changed\s+(?:the\s+)?cutting[ -]height\b[^\r\n]*\bto\s+[\p{L}0-9]"
        + @"|(?:please\s+)?(?:record|log|enter)\s+(?:the\s+)?(?:measured\s+)?(?:" + GreenSpeedEnglishLabel + @"|cutting[ -]height)\b"
        + @"|(?:ich habe|wir haben)\s+[^\r\n]*(?:grün(?:schnelligkeit|geschwindigkeit)\b[^\r\n]*\bgemessen|schnitthöhe\b[^\r\n]*\b(?:geändert|gemessen))\b"
        + @"|die\s+(?:gerade\s+)?gemessene\s+(?:grün(?:schnelligkeit|geschwindigkeit)|schnitthöhe)\s+(?:beträgt|ist|war)\b"
        + "|" + ReportedGreenSpeedGerman + @"[ \t]+(?:auf|für)[ \t]+[^\r\n;!?]{1,150}?[ \t]+"
        + ReportedGreenSpeedGermanValue + @"[ \t]+[\p{L}0-9]"
        + "|" + ReportedGreenSpeedGerman + @"[ \t]+" + ReportedGreenSpeedGermanValue + @"[ \t]+" + ReportedLengthStart
        + @"|(?:bitte\s+)?(?:erfasse|speichere)\s+(?:die\s+)?(?:grün(?:schnelligkeit|geschwindigkeit)|schnitthöhe)\b)";

    public static bool IsTurfRecordingRequest(string question)
        => Regex.IsMatch(question.Trim(), TurfRecordingCommandPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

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
