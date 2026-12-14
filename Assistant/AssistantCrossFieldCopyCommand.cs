namespace AmsRecords.Assistant;

public static class AssistantCrossFieldCopyCommand
{
    const string Field = "(?:\"[^\"\\r\\n]{1,120}\"|[^\"!?;\\r\\n]{1,120}?)";
    const string Year = "(?<year>" + AssistantCalendarDates.YearValuePattern + ")";
    const string SameEnglishRules = @"(?:the\s+)?same\s+(?:GP|growth[ -]potential)\s+rules";
    const string SameGermanRules = @"(?:(?:den|die)\s+gleichen|denselben|dieselben)\s+(?:GP|wachstumspotenzial)[- ]regeln";

    public const string English =
        $@"\A\s*(?:please\s+)?copy\s+(?:me\s+)?(?:the\s+)?(?:(?<approved>approved)\s+)?(?:fertili[sz]er\s+)?plan(?:\s+(?<plan>""[^""\r\n]{{1,120}}""))?\s+from\s+(?:(?:field|course)\s+)?(?<field>{Field})"
        + @"(?:(?<yearClause>\s+in\s+" + Year + @")|\s+(?<previousSeason>from\s+the\s+previous\s+season|last\s+season))?\s*,?\s+"
        + @"(?:and\s+(?:(?:adapt|recalculate|reschedule)\s+(?:the\s+)?nitrogen\s+applications\s+(?:to|with|using|under)"
        + @"|keep|preserve|use|reuse|apply)|using|with)\s+" + SameEnglishRules + @"[.!?]?\s*\z";

    public const string German =
        $@"\A\s*(?:bitte\s+)?kopiere\s+(?:mir\s+)?(?:den\s+)?(?:(?<approved>genehmigten|freigegebenen)\s+)?(?:dünge)?plan(?:\s+(?<plan>""[^""\r\n]{{1,120}}""))?\s+(?:vom\s+feld|von\s+der\s+anlage|von\s+(?:feld|anlage|golfplatz))\s+(?<field>{Field})"
        + @"(?:(?<yearClause>\s+(?:aus|im\s+jahr)\s+" + Year + @")|\s+(?<previousSeason>aus\s+der\s+vorsaison|aus\s+der\s+vorherigen\s+saison))?\s*,?\s+"
        + @"(?:und\s+passe\s+(?:die\s+)?stickstoff(?:gaben|anwendungen)\s+(?:nach|an)\s+" + SameGermanRules + @"(?:\s+an)?"
        + @"|(?:und\s+(?:verwende|nutze)|mit)\s+" + SameGermanRules
        + @"|und\s+behalte\s+" + SameGermanRules + @"\s+bei)[.!?]?\s*\z";

    public const string Choice =
        @"\A\s*(?:(?:please\s+)?(?:use|choose|review)\s+copy\s+option|(?:bitte\s+)?(?:wähle|verwende)\s+kopieroption)\s+"
        + @"(?<number>[1-6]|one|two|three|four|five|six|eins|zwei|drei|vier|fünf|sechs)[.!]?\s*\z";

    public const string SourceYearReply =
        @"\A\s*(?:source\s+year|quelljahr)(?:\s*[:=]\s*|\s+)(?<replyYear>" + AssistantCalendarDates.YearValuePattern + @")\s*[.!]?\s*\z";

    public const string SourceFieldReply =
        $@"\A\s*(?:source\s+field|source\s+course|quellanlage|quellfeld)(?:\s*[:=]\s*|\s+)(?<replyField>{Field})[.!]?\s*\z";

    public const string SourcePlanReply =
        $@"\A\s*(?:source\s+plan|quellplan)(?:\s*[:=]\s*|\s+)(?<replyPlan>{Field})[.!]?\s*\z";

    public const string SourcePlanAndYearReply =
        @"\A\s*(?:(?:source\s+plan|quellplan)(?:\s*[:=]\s*|\s+)"
        + @"|for\s+(?:that|the)\s+copy\s*[,:]?\s+(?:please\s+)?(?:use|choose)\s+(?:(?:the\s+)?plan\s+)?"
        + @"|für\s+(?:diese|die)\s+kopie\s*[,:]?\s+(?:bitte\s+)?(?:verwende|wähle)\s+(?:den\s+plan\s+)?)"
        + $"(?<replyPlan>{Field})"
        + @"(?:\s+(?:from|aus)\s+|\s*[,;]\s*(?:source\s+year|quelljahr)(?:\s*[:=]\s*|\s+))"
        + "(?<replyYear>" + AssistantCalendarDates.YearValuePattern + @")[.!]?\s*\z";

    public const string FollowUp = Choice + "|" + SourcePlanAndYearReply + "|" + SourceYearReply + "|" + SourceFieldReply + "|" + SourcePlanReply;
    public const string Pattern = English + "|" + German + "|" + FollowUp;
}
