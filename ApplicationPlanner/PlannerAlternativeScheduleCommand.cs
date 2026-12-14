using System.Globalization;
using System.Text.RegularExpressions;
using AmsRecords.Assistant;
using Ams.Shared.Assistant;

namespace AmsRecords.ApplicationPlanner;

public static class PlannerAlternativeScheduleCommand
{
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    const string CadenceCount = "(?:[0-9]{1,3}|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    const string CadenceUnit = @"(?:days?|weeks?|tagen?|wochen?)";
    const string EnglishFortnight = @"(?:(?:once\s+)?every\s+fortnight|once\s+(?:a|per)\s+fortnight|each\s+fortnight)";
    const string EnglishRepeated = @"(?:(?:once\s+)?every\s+(?:week|(?:other|second)\s+week|" + CadenceCount + @"\s+(?:days?|weeks?))|" + EnglishFortnight + ")";
    const string GermanRepeated = @"(?:einmal\s+)?alle\s+" + CadenceCount + @"\s+(?:tagen?|wochen?)";
    public const string EnglishCadence = @"(?:weekly|fortnightly|once\s+(?:a|per)\s+week|" + EnglishRepeated + ")";
    public const string CadencePattern = "(?:" + EnglishCadence + @"|wöchentlich|jede\s+(?:zweite\s+)?woche|einmal\s+pro\s+woche|zweiwöchentlich|vierzehntägig|" + GermanRepeated + ")";
    public const string ProgrammeIntervalPattern = "(?:" + CadencePattern + "|" + CadenceCount
        + @"\s+" + CadenceUnit + ")";
    const string BareStartingIntervalPrefix = @"(?:(?:every|alle)\s+)?";
    public const string ProgrammeStartingIntervalPattern = "(?:" + ProgrammeIntervalPattern + "|" + BareStartingIntervalPrefix + CadenceCount + ")";
    static readonly Regex BareInterval = new(@"\A" + BareStartingIntervalPrefix + "(?<count>" + CadenceCount + @")\z", Options);
    static readonly Regex IntervalWithUnit = new(@"\A(?:(?:once\s+)?every\s+|(?:einmal\s+)?alle\s+)?"
        + CadenceCount + @"\s+(?<unit>" + CadenceUnit + @")\z", Options);

    public static int? ReadStartingInterval(string source, string target)
    {
        var bare = BareInterval.Match(source.Trim());
        if (!bare.Success) return ReadInterval(source);
        var explicitUnit = IntervalWithUnit.Match(target.Trim());
        return explicitUnit.Success ? ReadInterval(bare.Groups["count"].Value + " " + explicitUnit.Groups["unit"].Value) : null;
    }

    public static int? ReadInterval(string answer)
    {
        var text = Regex.Replace(answer.Trim().TrimEnd('.', '!').TrimEnd().ToLowerInvariant(),
            @"\A(?:(?:(?:please|bitte)\s+)?(?:make (?:it|that)|switch to|use|apply|verwende|dünge)|please|bitte)\s+|(?:,?\s+(?:please|bitte))\z", "");
        text = Regex.Replace(text, @"[ \t]+", " ");
        text = Regex.Replace(text, @"\A(?:once (?=every )|einmal (?=alle ))", "");
        if (text is "weekly" or "every week" or "once a week" or "once per week" or "wöchentlich" or "jede woche" or "einmal pro woche") return 7;
        if (text is "fortnightly" or "every other week" or "every second week" or "jede zweite woche" or "zweiwöchentlich" or "vierzehntägig") return 14;
        if (Regex.IsMatch(text, @"\A" + EnglishFortnight + @"\z", Options)) return 14;
        var match = Regex.Match(text, @"\A(?:(?:every|alle)\s+)?(?<interval>[+-]?\d{1,3}|" + AssistantSpokenNumbers.CardinalPhrasePattern
            + @")(?:\s+(?<unit>days?|tagen?|weeks?|wochen?))?\z", Options);
        if (!match.Success) return null;
        var literal = match.Groups["interval"].Value;
        var count = int.TryParse(literal, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            ? number : AssistantSpokenNumbers.ReadCardinalPhrase(literal);
        return match.Groups["unit"].Value is "week" or "weeks" or "woche" or "wochen" ? count * 7 : count;
    }
    const string ReplacementName = """(?:"[^";!?\r\n]+"|[“„][^“”„;!?\r\n]+[“”]|[^;!?\r\n]+?)""";
    public const string ReplacementPattern = @"^\s*(?:(?:please|bitte)\s+)?(?:(?:replace|ersetze)\s+(?<old>" + ReplacementName
        + @")\s+(?:with|durch)\s+(?<new>" + ReplacementName + @")|(?:use|verwende)\s+(?<replacement>" + ReplacementName
        + @")\s+(?:instead|stattdessen))\s+(?:in\s+this\s+alternative|in\s+dieser\s+alternative)\s*[.!]?\s*$";
    public const string ReplacementRowReplyPrefix = @"^\s*(?:for that replacement|für diesen produktwechsel)\s*[,–:]\s*";
    static readonly Regex ReplaceProduct = new(ReplacementPattern, Options, TimeSpan.FromMilliseconds(100));
    public const string SharesPattern = @"^\s*(?:(?:please|bitte)\s+)?(?:set\s+(?:the\s+)?nitrogen\s+shares\s+in\s+this\s+alternative\s+to|setze\s+(?:die\s+)?stickstoffanteile\s+in\s+dieser\s+alternative\s+auf)\s+";
    public const string BasisReplyPrefix = @"^\s*(?:for that alternative schedule|für diesen alternativen düngeplan)\s*[,:]\s*";
    public const string ProgrammeReviewReplyPattern = @"^(?:for that fertili[sz]er review|für diese Düngeprüfung)(?:[ \t]*[,:.][ \t]*|[ \t]+)(?<answer>[\s\S]+)$";
    public const string EnglishLowerCost = @"(?:cheaper|lower[ -]cost|less[ \t]+expensive)";
    public const string EnglishStockPriority = @"(?:(?:(?:our|the)\s+)?(?:existing\s+)?stock(?:\s+on\s+hand)?"
        + @"|what\s+we\s+(?:already\s+)?have\s+in\s+stock)"
        + @"\s+(?:first|before\s+(?:buying|purchasing|ordering)\s+(?:more|anything\s+new|new\s+(?:stock|products)))";
    public const string EnglishStockPriorityVerb = @"(?:use(?:\s+up)?|prioriti[sz]e)\s+";
    public const string EnglishStockPriorityReply = "(?:" + EnglishStockPriorityVerb + ")?" + EnglishStockPriority;
    public const string NewReviewRequestPattern = @"^\s*(?:(?:(?:please\s+|(?:can|could|would)\s+you\s+(?:please\s+)?)?"
        + @"(?:find|make|create|prepare|draft)\s+(?:(?:a|an|the)\s+)?(?:separate\s+)?(?:(?:" + EnglishLowerCost + @"|weekly|fortnightly|fertili[sz]er)\s+){0,3}alternative\b"
        + @"|(?:please\s+)?(?:make|create|prepare|draft)\s+(?:(?:a|the)\s+)?(?:new\s+)?gp\s+(?:programme|program|schedule)\b"
        + @"|(?:bitte\s+)?(?:erstelle|entwirf|finde)\s+(?:(?:eine|einen)\s+)?(?:(?:günstigere|kostengünstigere|wöchentliche|zweiwöchentliche|vierzehntägige)\s+){0,2}(?:(?:dünge)?alternative|alternativen\s+düngeplan)\b))";
    public const string EnglishProgrammeSubject = @"(?:programme|program|schedule)";
    public const string GermanProgrammeSubject = @"(?:dünge)?programm";
    public const string EnglishProgrammeQualifier = @"(?:gp|fertili[sz]er)";
    const string ExistingProgrammeLead = @"^\s*(?:(?:please|bitte)\s+)?";
    const string CurrentProgrammeSubject = @"(?:(?:change|switch|set)\s+(?:(?:this|the|my|our)\s+)?(?:existing\s+)?"
        + @"(?:(?:" + EnglishProgrammeQualifier + @"\s+)?" + EnglishProgrammeSubject + @"|(?:application\s+)?interval)"
        + @"|(?:ändere|stelle)\s+(?:dieses|das|mein|unser)\s+(?:bestehende\s+)?(?:(?:gp[ -])?" + GermanProgrammeSubject
        + @"|(?:anwendungs)?intervall))";
    public const string CurrentProgrammeFromPrefix = ExistingProgrammeLead + @"(?:" + CurrentProgrammeSubject
        + @"|change|switch|wechsle|ändere)\s+(?:from|von)\s+";
    public const string CurrentProgrammeToPrefix = ExistingProgrammeLead + CurrentProgrammeSubject + @"\s+(?:to|auf)\s+";
    public const string ExistingProgrammeRequestPattern = ExistingProgrammeLead
        + @"(?:(?:change|switch|set)\s+(?:(?:this|the|my|our)\s+)?(?:existing\s+)?"
        + EnglishProgrammeQualifier + @"\s+" + EnglishProgrammeSubject + @"\b[^\r\n;?!]{0,360}?\s+to"
        + @"|(?:ändere|stelle)\s+(?:dieses|das|mein|unser)\s+(?:bestehende\s+)?(?:(?:gp[ -])?düngeprogramm|gp[ -]programm)"
        + @"\b[^\r\n;?!]{0,360}?\s+auf)\s+" + ProgrammeIntervalPattern + @"(?![\p{L}\d])";
    public const string SelectedProgrammeCadencePattern = "(?:" + CurrentProgrammeFromPrefix + ProgrammeStartingIntervalPattern
        + @"\s+(?:to|auf)\s+|" + CurrentProgrammeToPrefix + ")" + ProgrammeIntervalPattern + @"(?![\p{L}\d])";
    const string BasisChoiceLead = @"(?:(?:please|bitte|i\s+want\s+to|i['’]d\s+like\s+to)\s+)?(?:(?:keep|preserve|use|behalte|verwende|nutze|erhalte)\s+)?"
        + @"(?:(?:the|same|die|den|das|gleiche[nrms]?|bisherige[nrms]?)\s+)*";
    public const string EnglishAnnualBasis = @"(?:(?:annual|yearly)\s+(?:(?:nitrogen|N)(?:\s+total)?|total(?:\s+(?:of\s+)?(?:nitrogen|N))?)"
        + @"|(?:total\s+|amount\s+of\s+)?(?:nitrogen|N)\s+(?:per|each)\s+year)";
    const string EnglishTwentyEightDays = @"(?:twenty[ -]eight|28)\s+days";
    const string GermanTwentyEightDays = @"(?:achtundzwanzig|28)\s+tagen?";
    public const string FourWeekDosePeriod = @"(?:per|over|pro|je)\s+(?:(?:four|vier|4)\s+(?:weeks|wochen)|"
        + EnglishTwentyEightDays + "|" + GermanTwentyEightDays + ")";
    public const string EnglishFourWeekBasis = @"(?:(?:four|4)[\s-]+week\s+(?:(?:(?:nitrogen|N)\s+)?reference"
        + @"|(?:nitrogen|N)\s+(?:amount|budget|total|quantity))"
        + @"|(?:(?:amount|quantity|total)\s+of\s+)?(?:nitrogen|N)(?:\s+(?:amount|budget|total|quantity))?"
        + @"\s+per\s+(?:(?:four|4)\s+weeks|" + EnglishTwentyEightDays + "))";
    const string AnnualBasis = "(?:" + EnglishAnnualBasis + @"|jahresstickstoff(?:menge)?"
        + @"|jährliche[nrms]?\s+(?:stickstoffmenge|gesamtstickstoff)|(?:gesamtstickstoff|stickstoffmenge)\s+pro\s+jahr)";
    public const string GermanFourWeekBasis = @"(?:(?:vier|4)[\s-]*wochen[\s-]*(?:stickstoff[\s-]*)?referenz"
        + @"|(?:vier|4)[\s-]*wöchige[nrms]?\s+(?:stickstoff)?referenz"
        + @"|stickstoffmenge\s+(?:pro|je)\s+(?:(?:vier|4)\s+wochen|" + GermanTwentyEightDays + "))";
    const string FourWeekBasis = "(?:" + EnglishFourWeekBasis + "|" + GermanFourWeekBasis + ")";
    const string BasisChoiceEnd = @"(?:\s+(?:as\s+(?:before|in\s+the\s+original(?:\s+plan)?|the\s+original(?:\s+plan)?)"
        + @"|wie\s+(?:bisher|im\s+ursprünglichen\s+plan)|bei|beibehalten))?";
    const string PoliteEnd = @"(?:,?\s+(?:please|bitte))?\s*[.!]?\s*";
    const string NumberedBasisOption = @"(?:(?:the|die)\s+)?(?:option|choice|auswahl|möglichkeit)\s+(?:(?:number|nummer)\s+)?";
    const string AnnualBasisOption = @"(?:(?:(?:the|die)\s+)?(?:first|1st|erste)(?:\s+(?:one|option|choice|möglichkeit))?"
        + "|" + NumberedBasisOption + @"(?:1|one|eins)|per year|pro jahr)";
    const string FourWeekBasisOption = @"(?:(?:(?:the|die)\s+)?(?:second|2nd|zweite)(?:\s+(?:one|option|choice|möglichkeit))?"
        + "|" + NumberedBasisOption + @"(?:2|two|zwei))";
    public const string ExplicitBasisPattern = @"^\s*" + BasisChoiceLead + "(?:" + AnnualBasis + "|" + FourWeekBasis + ")" + BasisChoiceEnd + PoliteEnd + "$";
    const string OpenAlternativeCadencePattern = @"^\s*(?:(?:please\s+)?(?:find a cheaper alternative using " + EnglishStockPriority
        + @"|(?:make|create|prepare|draft)\s+(?:a\s+)?(?:weekly|fortnightly)\s+(?:fertili[sz]er\s+)?alternative"
        + @"(?:\s+and\s+keep\s+(?:" + AnnualBasis + "|" + FourWeekBasis + ")"
        + @"(?:\s+and\s+(?:the\s+)?(?:" + AnnualBasis + "|" + FourWeekBasis + @"))?)?)"
        + "|" + EnglishAlternativeWithApplications + @"(?:applications\s+" + EnglishFortnight + ")"
        + @"|(?:bitte\s+)?(?:erstelle|entwirf)\s+(?:eine\s+)?(?:wöchentlich|zweiwöchentlich|vierzehntägig)e\s+(?:dünge)?alternative)"
        + PoliteEnd + "$";
    public static string OpenAlternativeSchedulePattern => OpenAlternativeCadencePattern + "|" + OpenAlternativeCutoffEditPattern;
    public const string NitrogenExclusionLead = @"(?:(?:(?:apply\s+)?no nitrogen|do not apply nitrogen|skip (?:applications|nitrogen))\s+(?:(?:when|whenever)\s+(?:the\s+)?(?:gp|growth[ -]potential)\s+is\s+)?(?:below|under|less\s+than)\s+|(?:kein(?:en)?\s+stickstoff|keine\s+anwendungen)\s+unter\s+)";
    public const string CutoffReplyLead = @"(?:(?:(?:gp|growth potential)\s+)?cutoff\s+(?:(?:at|of)\s+)?|" + NitrogenExclusionLead
        + @"|(?:set|change)\s+(?:the\s+)?(?:(?:gp|growth potential)\s+)?cutoff\s+to\s+"
        + @"|(?:setze|ändere)\s+(?:die\s+)?(?:gp-grenze|wachstumspotenzialgrenze)\s+auf\s+"
        + @"|(?:gp-grenze|wachstumspotenzialgrenze)\s+(?:bei\s+)?)";
    public const string SeasonalThresholdAmount = @"[+-]?\d{1,4}(?:[.,]\d{1,6})?|" + AssistantSpokenNumbers.CardinalPhrasePattern;
    public const string SeasonalThresholdUnit = @"\s*(?:%|percent\b|prozent\b)";
    const string SeasonalThreshold = "(?:" + SeasonalThresholdAmount + ")" + SeasonalThresholdUnit;
    public const string BareCutoffReplyPattern = SeasonalThreshold;
    public const string SeasonalStartPattern =
        @"\b(?:(?:start(?:ing)?|begin(?:ning)?|from)\s+(?:as soon as\s+|when\s+)?(?:the\s+)?(?:growth potential|GP)\s+(?:first\s+)?(?:reaches|rises to)\s+" + SeasonalThreshold
        + @"|(?:start(?:ing)?|begin(?:ning)?)\s+at\s+" + SeasonalThreshold + @"\s+(?:growth[ -]potential|GP)\b"
        + @"|(?:starte|beginne)\s+bei\s+" + SeasonalThreshold + @"\s+(?:wachstumspotenzial|GP)\b"
        + @"|(?:sobald|wenn)\s+(?:das\s+)?(?:wachstumspotenzial|GP)\s+(?:erstmals\s+)?" + SeasonalThreshold + @"\s+erreicht\b)";
    public const string SeasonalStopPattern =
        @"\b(?:(?:end(?:ing)?|stop(?:ping)?|until)\s+(?:when\s+)?(?:it|(?:the\s+)?(?:growth potential|GP))\s+(?:falls|drops|goes)\s+(?:below|under)\s+" + SeasonalThreshold
        + @"|(?:end(?:ing)?|stop(?:ping)?)\s+(?:below|under)\s+" + SeasonalThreshold + @"\s+(?:growth[ -]potential|GP)\b"
        + @"|(?:stoppe|beende)\s+unter\s+" + SeasonalThreshold + @"\s+(?:wachstumspotenzial|GP)\b"
        + @"|(?:bis|bevor)\s+(?:das\s+)?(?:wachstumspotenzial|GP)\s+unter\s+" + SeasonalThreshold + @"\s+fällt\b)";
    const string SeasonalRuleJoin = @"(?:\s+(?:and|und)\s+|\s*[,.;]\s*(?:(?:and|und)\s+)?)";
    const string ShortSeasonalWindow = "(?:" + SeasonalStartPattern + "(?:" + SeasonalRuleJoin + SeasonalStopPattern + ")?|"
        + SeasonalStopPattern + "(?:" + SeasonalRuleJoin + SeasonalStartPattern + ")?)";
    public const string CutoffPotentialSuffix = @"(?:\s+(?:growth[ -]potential|gp|wachstumspotenzial))?";
    const string ShortCutoff = "(?:" + CutoffReplyLead + ")?" + BareCutoffReplyPattern + CutoffPotentialSuffix;
    const string ShortCadenceWithDates = @"(?:(?:apply|use|make (?:it|that)|switch to|dünge|verwende)\s+)?" + ProgrammeIntervalPattern
        + @"(?:(?:\s*,\s*|\s+)(?:from|between|von|vom|through|until|bis)\s+[^;!?\r\n]{1,145}?)?";
    public const string ShortProgrammeCadenceReplyPattern = @"^\s*" + ShortCadenceWithDates + PoliteEnd + "$";
    const string ShortDetailJoin = @"(?:\s*[,;]\s*(?:(?:and|und)\s+)?|\.\s+|\s+(?:and|und)\s+|\s*,?\s+with\s+(?:(?:a|the)\s+)?)";
    const string ShortBasisDetail = BasisChoiceLead + "(?:" + AnnualBasis + "|" + FourWeekBasis + ")" + BasisChoiceEnd;
    const string ShortBasisCompanion = "(?:" + ShortCadenceWithDates + "|" + ShortCutoff
        + "|" + EnglishStockPriorityReply + @"|lagerbestand\s+zuerst|verwende\s+zuerst\s+den\s+lagerbestand)";
    const string ShortBasisOption = "(?:" + AnnualBasisOption + "|" + FourWeekBasisOption + ")";
    const string ShortBasisOptionDetails = "(?:" + ShortBasisOption + ShortDetailJoin + ShortBasisCompanion + "(?:" + ShortDetailJoin + ShortBasisCompanion + ")?"
        + "|" + ShortBasisCompanion + ShortDetailJoin + ShortBasisOption + "(?:" + ShortDetailJoin + ShortBasisCompanion + ")?"
        + "|" + ShortBasisCompanion + ShortDetailJoin + ShortBasisCompanion + ShortDetailJoin + ShortBasisOption + ")";
    public const string ShortNumberedBasisReplyPattern = @"^\s*" + ShortBasisOptionDetails + PoliteEnd + "$";
    public const string ShortProgrammeReviewReplyPattern = @"^\s*(?:" + ShortBasisDetail
        + "|" + AnnualBasisOption + "|" + FourWeekBasisOption + "|" + ShortCadenceWithDates + "|" + EnglishStockPriorityReply
        + @"|(?:(?:keep|preserve|use|behalte|verwende)\s+)?(?:(?:the|same|die|gleiche)\s+)*"
        + "(?:" + CadencePattern + @"|stock\s+first|lagerbestand\s+zuerst|manual\s+products|manuelle\s+produkte"
        + "|" + ShortCutoff + @"|[0-9]{4}-[0-9]{1,2}-[0-9]{1,2}|[0-9]{1,2}\.[0-9]{1,2}\.[0-9]{4})"
        + "|" + ShortCutoff + ShortDetailJoin + ShortCadenceWithDates
        + "|" + ShortCadenceWithDates + ShortDetailJoin + ShortCutoff
        + "|" + ShortBasisDetail + ShortDetailJoin + ShortBasisCompanion + "(?:" + ShortDetailJoin + ShortBasisCompanion + ")?"
        + "|" + ShortBasisCompanion + ShortDetailJoin + ShortBasisDetail + "(?:" + ShortDetailJoin + ShortBasisCompanion + ")?"
        + "|" + ShortBasisCompanion + ShortDetailJoin + ShortBasisCompanion + ShortDetailJoin + ShortBasisDetail
        + "|" + ShortBasisOptionDetails + "|" + ShortSeasonalWindow + ")" + PoliteEnd + "$|" + AssistantSeasonBaseCommand.NumberedChoice;
    public const string ReviewAttachmentReferencePattern = @"\b(?:(?:this|the|my|our)\s+(?:attached\s+|uploaded\s+)?(?:photo|image|pdf|attachment)"
        + @"|(?:attached|uploaded)\s+(?:photo|image|label|(?:(?:soil|(?:irrigation\s+)?water|lab(?:oratory)?)\s+)?report|file|document|spreadsheet|table|list)"
        + @"|(?:this|the)\s+(?:product\s+)?label|(?:dieses|das|dem|die)\s+(?:angehängt\w*\s+|hochgeladen\w*\s+)?(?:foto|bild|etikett|pdf|anhang)"
        + @"|(?:angehängt\w*|hochgeladen\w*)\s+(?:foto|bild|etikett|(?:(?:boden|(?:bewässerungs)?wasser|labor))?bericht|datei|dokument|tabelle|liste))\b";

    public const string ProgrammeZoneInput = "zone";
    public const string ProgrammePlanInput = "source_plan";
    public const string ProgrammeDoseInput = "dose";
    public const string ProgrammeAreaInput = "area";
    public const string ProgrammeBasisInput = "dose_basis";
    public const string ProgrammeSeasonInput = "season_threshold";
    public const string ProgrammeDateInput = "date";
    public const string ProgrammeIntervalInput = "interval";
    public const string NewProgrammeIntervalInput = "new_programme_interval";
    public const string ProgrammeStartingIntervalInput = "starting_interval";
    public const string ProgrammeAlternativeBasisInput = "alternative_basis";
    public const string ProgrammeStartingIntervalReplyPattern = @"^\s*" + ProgrammeIntervalPattern + PoliteEnd + "$";
    public const string ProgrammeIntervalInputPattern = @"^\s*(?:(?:please|bitte)\s+)?(?:(?:make it|use|apply|verwende|dünge)\s+)?(?:"
        + ProgrammeStartingIntervalPattern + @"|[+-]\d{1,3}(?:\s+" + CadenceUnit + ")?)" + PoliteEnd + "$";
    const string ProgrammeInputLead = @"^[ \t]*(?!(?:(?:please|bitte)\s+)?(?:show|open|compare|change|create|save|cancel|what|how|why|which|zeige|öffne|vergleiche|ändere|erstelle|speichere|abbrechen|was|wie|warum|welche)\b)";
    public const string ProgrammeZoneInputPattern = ProgrammeInputLead + @"[^?\r\n]{1,250}$";
    public const string ProgrammePlanInputPattern = ProgrammeInputLead + @"[^?\r\n]{1,250}$";
    const string SpokenDecimalAmount = "(?:[0-9]+|" + AssistantSpokenNumbers.CardinalPhrasePattern + @")\s+(?:point|komma)\s+"
        + "(?:" + AssistantSpokenNumbers.DigitPattern + @")(?:\s+(?:" + AssistantSpokenNumbers.DigitPattern + @")){0,5}";
    const string ProgrammeDoseReply = @"[ \t]*(?:(?:please|bitte)\s+)?(?:(?:use|verwende)\s+)?(?:[0-9]{1,8}(?:[.,][0-9]{1,6})?|"
        + SpokenDecimalAmount + "|" + AssistantSpokenNumbers.CardinalPhrasePattern + @")[ \t]*\p{L}[^?;\r\n]{0,135}?";
    public const string ProgrammeDoseInputPattern = "^" + ProgrammeDoseReply + "$";
    public const string ProgrammeCutoffJoin = @"(?:\s*[,;]\s*(?:(?:and|und)\s+)?|\s+(?:and|und)\s+)";
    const string EarlyProgrammeDoseBody = @"(?=[^?\r\n]*(?:\b(?:nitrogen|stickstoff|N)|(?<=[gbzt])N)\b)"
        + ProgrammeDoseReply + "(?:" + ProgrammeCutoffJoin + CutoffReplyLead + @"[^?;\r\n]{1,90}?)?";
    public const string EarlyProgrammeDoseInputPattern = "^" + EarlyProgrammeDoseBody + "$";
    const string CadenceDirective = @"(?:(?:please|bitte)\s+)?(?:(?:make it|use|apply|applied|verwende|dünge)\s+)?";
    const string CadenceDoseSeparator = @"(?:[ \t]*[,;.][ \t]+(?:(?:and|und)\s+)?|\s+(?:and|und|with|mit)\s+)";
    public const string ProgrammeCadenceDoseInputPattern = @"^\s*(?:" + CadenceDirective
        + "(?<cadenceFirst>" + ProgrammeIntervalPattern + ")" + CadenceDoseSeparator + "(?<doseLast>" + EarlyProgrammeDoseBody + ")"
        + "|(?<doseFirst>" + EarlyProgrammeDoseBody + ")" + CadenceDoseSeparator + CadenceDirective
        + "(?<cadenceLast>" + ProgrammeIntervalPattern + "))"
        + "(?:" + ShortDetailJoin + "(?<window>" + ShortSeasonalWindow + "))?" + PoliteEnd + "$";
    static readonly Regex ProgrammeCadenceDose = new(ProgrammeCadenceDoseInputPattern, Options, TimeSpan.FromMilliseconds(100));

    public static (string Cadence, string Dose, string? Window)? ReadProgrammeCadenceDose(string question)
    {
        if (question.Length > 300 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = ProgrammeCadenceDose.Match(question);
        if (!match.Success) return null;
        var window = match.Groups["window"] is { Success: true } seasonal ? seasonal.Value : null;
        return match.Groups["cadenceFirst"] is { Success: true } first
            ? (first.Value, match.Groups["doseLast"].Value, window)
            : (match.Groups["cadenceLast"].Value, match.Groups["doseFirst"].Value, window);
    }
    public const string ProgrammeAreaInputPattern = ProgrammeInputLead + @"[\p{L}\p{N}\p{M} /.,^-]{1,80}[.!]?$";
    const string DoseBasisLead = @"(?:(?:it(?:\s+is|['’]s)|that(?:\s+is|['’]s)|es\s+ist)\s+)?";
    const string PerApplicationDoseBasis = @"^\s*" + DoseBasisLead + @"(?:per\s+(?:application|dose)|each application|pro Anwendung|je Anwendung)" + PoliteEnd + "$";
    const string FourWeekDoseBasis = @"^\s*" + DoseBasisLead + "(?:" + FourWeekDosePeriod
        + "|" + BasisChoiceLead + @"(?:(?:a|eine)\s+)?" + FourWeekBasis + BasisChoiceEnd + ")" + PoliteEnd + "$";
    public const string ProgrammeBasisInputPattern = PerApplicationDoseBasis + "|" + FourWeekDoseBasis + "|" + ProgrammeDoseInputPattern;
    public const string ProgrammeSeasonInputPattern = @"^\s*(?:" + SeasonalThresholdAmount + "|" + SpokenDecimalAmount + ")(?:"
        + SeasonalThresholdUnit + ")?" + PoliteEnd + "$";
    static readonly Regex ProgrammeSeasonWindowReply = new(@"^\s*" + ShortSeasonalWindow + PoliteEnd + "$",
        Options, TimeSpan.FromMilliseconds(100));
    static readonly string ProgrammeDateLiteral = "(?:" + AssistantCalendarDates.DateLiteralPattern
        + @"|[0-9]{1,2}/[0-9]{1,2}/[0-9]{4})";
    static readonly string ProgrammeDateReply =
        @"(?:(?:please\s+use|use|on|am|from|between|through|until|von|vom|bis(?:\s+zum)?)\s+)?"
        + ProgrammeDateLiteral + @"(?:\s+(?:through|to|until|and|bis(?:\s+zum)?|[-–—])\s+" + ProgrammeDateLiteral + ")?";
    public static string ProgrammeDateInputPattern { get; } = @"^\s*" + ProgrammeDateReply + PoliteEnd + "$";
    const string LabelledCutoff = CutoffReplyLead + BareCutoffReplyPattern + CutoffPotentialSuffix;
    public static string EarlyProgrammeTimingInputPattern { get; } = @"^\s*(?:" + LabelledCutoff
        + "(?:" + ShortDetailJoin + ProgrammeDateReply + ")?|" + ProgrammeDateReply
        + "(?:" + ShortDetailJoin + LabelledCutoff + ")?)" + PoliteEnd + "$";
    static readonly string AlternativeDateBounds = @"(?:(?:from|between|von|vom)\s+" + ProgrammeDateLiteral
        + @"(?:\s+(?:through|to|until|and|bis(?:\s+zum)?)\s+" + ProgrammeDateLiteral + @")?"
        + @"|(?:through|until|bis(?:\s+zum)?)\s+" + ProgrammeDateLiteral + ")";
    static readonly string OpenAlternativeCutoffEditPattern = @"^\s*(?:(?:please|bitte)\s+)?(?<details>" + LabelledCutoff
        + "(?:" + ShortDetailJoin + AlternativeDateBounds + ")?|" + AlternativeDateBounds + ShortDetailJoin + LabelledCutoff
        + ")(?:" + ShortDetailJoin + @"(?:keep\s+everything\s+else\s+(?:the\s+same|unchanged)|alles\s+andere\s+unverändert\s+lassen))?"
        + PoliteEnd + "$";

    public static string? ReadOpenAlternativeCutoffEdit(string question)
        => question.Length <= 480 && !ReferencesAttachment(question)
            && Regex.Match(question, OpenAlternativeCutoffEditPattern, Options, TimeSpan.FromMilliseconds(150)) is { Success: true } match
            ? match.Groups["details"].Value : null;

    public static bool UsesSavedPlanningData(string question, bool awaitingProgrammeReply, bool hasSelectedProgramme = false,
        string? pendingInput = null)
        => question.Length <= 4000 && !ReferencesAttachment(question)
            && (Regex.IsMatch(question, NewReviewRequestPattern, Options) || ReferencesProgrammeReview(question)
                || Regex.IsMatch(question, ExistingProgrammeRequestPattern, Options)
                || hasSelectedProgramme && Regex.IsMatch(question, SelectedProgrammeCadencePattern, Options)
                || awaitingProgrammeReply && (Regex.IsMatch(question, ShortProgrammeReviewReplyPattern, Options)
                    || MatchesPendingProgrammeInput(question, pendingInput)));

    public static bool MatchesPendingProgrammeInput(string question, string? pendingInput)
        => pendingInput switch
        {
            ProgrammeZoneInput => Regex.IsMatch(question, ProgrammeZoneInputPattern, Options),
            ProgrammePlanInput => Regex.IsMatch(question, ProgrammePlanInputPattern, Options),
            ProgrammeDoseInput => Regex.IsMatch(question, ProgrammeDoseInputPattern, Options) || IsProgrammeScheduleReply(question)
                || ReadProgrammeCadenceDose(question) is not null,
            ProgrammeAreaInput => Regex.IsMatch(question, ProgrammeAreaInputPattern, Options) || IsProgrammeScheduleReply(question)
                || ReadProgrammeCadenceDose(question) is not null,
            ProgrammeBasisInput => Regex.IsMatch(question, ProgrammeBasisInputPattern, Options) || IsProgrammeScheduleReply(question)
                || ReadProgrammeCadenceDose(question) is not null,
            ProgrammeSeasonInput => Regex.IsMatch(question, ProgrammeSeasonInputPattern, Options)
                || question.Length <= 220 && ProgrammeSeasonWindowReply.IsMatch(question)
                || ReadProgrammeCadenceDose(question) is not null,
            ProgrammeDateInput => Regex.IsMatch(question, ProgrammeDateInputPattern, Options) || IsEarlyProgrammeTiming(question),
            ProgrammeAlternativeBasisInput => IsProgrammeScheduleReply(question),
            ProgrammeIntervalInput => Regex.IsMatch(question, ProgrammeIntervalInputPattern, Options)
                || Regex.IsMatch(question, ShortProgrammeReviewReplyPattern, Options),
            NewProgrammeIntervalInput => MatchesPendingProgrammeInput(question, ProgrammeIntervalInput)
                || IsEarlyProgrammeDose(question) || IsEarlyProgrammeTiming(question) || ReadProgrammeCadenceDose(question) is not null,
            ProgrammeStartingIntervalInput => Regex.IsMatch(question, ProgrammeStartingIntervalReplyPattern, Options),
            _ => false
        };

    static bool IsProgrammeScheduleReply(string question)
        => Regex.IsMatch(question, ShortProgrammeReviewReplyPattern, Options) || Regex.IsMatch(question, ProgrammeDateInputPattern, Options);

    public static bool IsEarlyProgrammeDose(string question) => Regex.IsMatch(question, EarlyProgrammeDoseInputPattern, Options);
    public static bool IsEarlyProgrammeTiming(string question) => question.Length <= 480 && question.IndexOfAny(['\r', '\n']) < 0
        && Regex.IsMatch(question, EarlyProgrammeTimingInputPattern, Options);

    public static string? ReadProgrammeDoseBasis(string answer)
        => Regex.IsMatch(answer, PerApplicationDoseBasis, Options) ? "per_application"
            : Regex.IsMatch(answer, FourWeekDoseBasis, Options) ? "four_week_reference" : null;

    public static bool ReferencesProgrammeReview(string question) => Regex.IsMatch(question, ProgrammeReviewReplyPattern, Options);
    public static bool ReferencesAttachment(string question) => Regex.IsMatch(question, ReviewAttachmentReferencePattern, Options);
    const string EnglishAlternativeWithApplications = @"(?:make|create|prepare|draft)\s+(?:(?:an?|the)\s+)?(?:separate\s+)?(?:fertili[sz]er\s+)?alternative(?:\s+(?:plan|programme|program))?\s+with\s+";
    public const string EnglishTrailingCadence = EnglishAlternativeWithApplications
        + @"(?:(?<cadence>weekly|fortnightly)\s+applications|applications\s+(?<cadence>" + EnglishRepeated + "))";
    public const string GermanTrailingCadence = @"(?:erstelle|entwirf)\s+(?:einen\s+)?alternativen\s+düngeplan\s+mit\s+"
        + @"(?:(?<cadence>wöchentlich|zweiwöchentlich|vierzehntägig)en\s+anwendungen|anwendungen\s+(?<cadence>" + GermanRepeated + "))";
    public const string ShareReplyPrefix = @"^\s*(?:for those nitrogen shares|für diese stickstoffanteile)\s*[,;:]\s*";
    public const string ShortShareReply = @"^\s*(?:[0-9]{1,3}(?:[.,][0-9]{1,6})?|[\p{L}]+(?:[ -]+[\p{L}]+){0,8})\s*(?:%|percent|prozent)\s*[.!]?\s*$";
    // This bounded prefix check is linear and must tolerate a busy request thread.
    static readonly Regex SharesLead = new(SharesPattern, Options | RegexOptions.NonBacktracking, Regex.InfiniteMatchTimeout);
    static readonly Regex ReplyPrefix = new(ShareReplyPrefix, Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex ShortReply = new(ShortShareReply, Options, TimeSpan.FromMilliseconds(100));
    public static bool RequestsShares(string question) => question.Length <= 2400 && SharesLead.IsMatch(question);

    public static SupportAssistantMessageDto? ShareReplyContext(string question, IReadOnlyList<SupportAssistantMessageDto> history, Guid? field)
    {
        if (field is null || question.Length > 2400) return null;
        bool Match(SupportAssistantMessageDto? message) => message is { Role: "assistant", ScopeKnown: true, AlternativeShareReview: not null }
            && message.FieldPubId == field;
        if (ReplyPrefix.IsMatch(question)) return history.LastOrDefault(message => Match(message));
        return ShortReply.IsMatch(question) && Match(history.LastOrDefault()) ? history[^1] : null;
    }

    public static (string? OldName, string NewName)? ReadReplacement(string question)
    {
        if (question.Length > 360 || ReplaceProduct.Match(question) is not { Success: true } match) return null;
        var oldName = ProductName("old");
        var newName = ProductName(match.Groups["old"].Success ? "new" : "replacement");
        if (newName.Length is < 1 or > 150 || match.Groups["old"].Success && (oldName.Length is < 1 or > 150)) return null;
        return (match.Groups["old"].Success ? oldName : null, newName);

        string ProductName(string group) => match.Groups[group].Value.Trim().Trim('"', '“', '”', '„').Trim();
    }

    public static string? ReplacementRowAnswer(string question, bool immediate)
    {
        var lead = Regex.Match(question, ReplacementRowReplyPrefix, Options);
        if (!lead.Success && !immediate) return null;
        var name = question[lead.Length..].Trim().TrimEnd('.').Trim().Trim('"', '“', '”', '„').Trim();
        return name.Length is > 0 and <= 150 ? name : null;
    }

    public static string ReplacementInstruction(string oldName, string newName)
        => $"Replace \"{oldName}\" with \"{newName}\" in this alternative.";

    public static bool MatchesEdit(string question) => ReadBasisReply(question) is not null
        || ReadOpenAlternativeCutoffEdit(question) is not null
        || ReadExplicitBasis(question) is not null || ReadBasisOption(question) is not null
        || Regex.IsMatch(question, ShortNumberedBasisReplyPattern, Options)
        || Regex.IsMatch(question, $@"\A\s*(?:(?:please|bitte)\s+)?(?:{EnglishTrailingCadence}|{GermanTrailingCadence})(?=\s|[,.;!?]|\z)", Options)
        || Regex.IsMatch(question,
        """
        ^\s*(?:(?:please|bitte)\s+)?
        (?:(?:change|switch)(?:\s+(?:this|the|my|our)\s+(?:existing\s+)?(?:gp\s+)?(?:programme|program|schedule))?\s+(?:from|to)\s+
            |(?:wechsle|ändere)\s+(?:von|auf)\s+
            |(?:use|set|apply|schedule|verwende|dünge|make\s+it)\s+)?
        (?: weekly|fortnightly|every\s+|(?:once\s+(?:a|per|every)\s+|each\s+)fortnight\b|wöchentlich|zweiwöchentlich|vierzehntägig|alle\s+
            |(?:make|create|prepare|draft)\s+(?:(?:an?|the)\s+)?(?:weekly|fortnightly|every\s+[^.!?]+)\s+(?:fertili[sz]er\s+)?alternative\b
            |(?:erstelle|entwirf)\s+(?:eine\s+)?(?:wöchentlich|zweiwöchentlich|vierzehntägig)e\s+(?:dünge)?alternative\b
            |(?:gp\s+|growth\s+potential\s+)?cutoff|gp[ -]grenze
            |(?:skip\s+applications|no\s+nitrogen|keine\s+anwendungen|kein\s+stickstoff)\s+
            |(?:from|von|vom)\s+|(?:the\s+)?date\s+range
            |(?:keep|preserve|behalte)\s+|annual\s+nitrogen|(?:total\s+)?nitrogen\s+per\s+year|jahresstickstoff|four-week|jährlich|vier[- ]wochen
            |manual\s+(?:replacement\s+products|products|replacements)|manuelle\s+produkte
            |stock\s+first|find\s+(?:a\s+cheaper\s+alternative|cheaper\s+purchases)|zuerst\s+den\s+lagerbestand)
        """, Options | RegexOptions.IgnorePatternWhitespace);

    public static string? ReadExplicitBasis(string question)
    {
        if (Regex.IsMatch(question, @"\A\s*" + BasisChoiceLead + AnnualBasis + BasisChoiceEnd + PoliteEnd + @"\z", Options))
            return "preserve_annual";
        if (Regex.IsMatch(question, @"\A\s*" + BasisChoiceLead + FourWeekBasis + BasisChoiceEnd + PoliteEnd + @"\z", Options))
            return "four_week_reference";
        return null;
    }

    public static string? ReadBasisOption(string question)
    {
        var answer = question.Trim().TrimEnd('.', '!', '?').TrimEnd();
        var option = Regex.Match(answer,
            @"\A(?:(?<annual>" + AnnualBasisOption + ")|" + FourWeekBasisOption + ")"
            + @"(?:,?\s+(?:please|bitte))?\z", Options);
        return !option.Success ? null : option.Groups["annual"].Success ? "preserve_annual" : "four_week_reference";
    }

    public static string? ReadBasisReply(string question)
        => question.Length <= 4000 && Regex.Match(question, BasisReplyPrefix, Options) is { Success: true } match
            ? question[match.Length..].Trim() : null;

    public static IReadOnlyList<SupportAssistantMessageDto> FollowUpHistory(IReadOnlyList<SupportAssistantMessageDto> history,
        Guid? field, string? question = null)
    {
        if (field is null) return [];
        var explicitReply = question is not null && ReadBasisReply(question) is not null;
        for (var index = history.Count - 1; index >= 1; index--)
        {
            var reply = history[index];
            var instruction = history[index - 1];
            if (reply is { Role: "assistant", ScopeKnown: true } && reply.FieldPubId == field
                && (!explicitReply || reply.AlternativeBasisReview is not null)
                && instruction is { Role: "user", ScopeKnown: true } && instruction.FieldPubId == field)
                return [new("user", instruction.Content, field, true),
                    new("assistant", reply.Content, field, true) { AlternativeBasisReview = reply.AlternativeBasisReview }];
            if (!explicitReply) break;
        }
        return [];
    }
}
