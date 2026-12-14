using System.Globalization;
using System.Text.RegularExpressions;
using AmsRecords.Assistant;
using Ams.Shared.Assistant;

namespace AmsRecords.ApplicationPlanner;

public static class AssistantSeasonBaseCommand
{
    const string Year = "(?<year>" + AssistantCalendarDates.YearValuePattern + ")";
    const string EnglishPlanCreation = @"(?:please\s+)?(?:let['’]s\s+)?(?:start|create|prepare)\s+(?:a\s+)?";
    const string GermanPlanCreation = @"(?:bitte\s+)?(?:erstelle|starte)\s+einen\s+";
    const string PlanYear = @"\s+(?:for|für)\s+" + Year;
    const string NameCannotInclude = @"\b(?:with|using|from|based on|and|for|in|budget|purpose|strategy|mit|aus|und|für|im|auf Grundlage|auf Basis|etat|zweck|strategie)\b";
    const string ExactPlanName = """(?:["“„](?<name>[^"“”„\r\n]{1,120})["“”]|(?<name>(?:(?!"""
        + NameCannotInclude + """)[^"“”„\r\n;,:!?]){1,120}?))""";
    const string NamedPlan = @"\s+(?:called|named|namens)\s+" + ExactPlanName;
    const string PlanNameAndYear = "(?:" + NamedPlan + PlanYear + "|(?:" + PlanYear + ")?" + NamedPlan + ")";
    const string CreationEnd = @"[.!]?\s*$";
    public const string BlankStart = "^(?:" + EnglishPlanCreation + @"blank\s+fertili[sz]er\s+plan|"
        + GermanPlanCreation + @"leeren\s+düngeplan)(?:" + PlanNameAndYear + "|(?:" + PlanYear + ")?)" + CreationEnd;
    public const string NamedPlanCreationPattern = "^(?:" + EnglishPlanCreation + @"(?:new\s+|blank\s+)?fertili[sz]er\s+plan|"
        + GermanPlanCreation + @"(?:neuen|leeren)\s+düngeplan)" + PlanNameAndYear + CreationEnd;
    static readonly Regex NamedPlanCreation = new(NamedPlanCreationPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static (string Name, int? Year)? ReadNamedPlanCreation(string instruction)
    {
        var command = NamedPlanCreation.Match(instruction.Trim());
        var name = command.Groups["name"].Value.Trim();
        if (name.Length == 0) return null;
        var year = command.Groups["year"];
        if (!year.Success) return (name, null);
        return AssistantCalendarDates.ReadYearValue(year.Value) is >= 1900 and <= 2100 and var statedYear
            ? (name, statedYear) : null;
    }

    const string PlanVerbEnding = @"(?:\s+(?:erstellen|beginnen))?";
    const string SourceClause = @"(?:\s*[,.;]\s*(?=[^\s.!?])|\s+(?:using|from|based\s+on|mit|auf\s+(?:basis|grundlage))\s+)(?<source>[^\r\n]{1,200})";
    public const string Start = """^(?:(?:please\s+)?(?:let['’]s\s+)?(?:start|create|prepare)\s+(?:a\s+)?(?:new\s+)?fertili[sz]er\s+plan|(?:lass\s+uns\s+einen\s+neuen|(?:bitte\s+)?(?:erstelle|starte)\s+einen\s+neuen)\s+düngeplan)(?:"""
        + PlanNameAndYear + "|(?:" + PlanYear + ")?)" + PlanVerbEnding + "(?:" + SourceClause + ")?" + CreationEnd;

    public const string TargetYearReply = @"^(?:(?:target\s+year|new\s+plan\s+year|zieljahr)(?:\s*:\s*|\s+)" + Year
        + "(?:" + SourceClause + ")?|" + Year + SourceClause + ")" + CreationEnd;

    const string SourceYear = @"\s+(?:from|for|aus|von|für)\s+(?:" + Year
        + @"|(?<previous>(?:the\s+)?previous\s+year|last\s+year|(?:dem\s+)?vorjahr))";
    const string SourceName = @"\s+(?:named|called|namens)\s+" + ExactPlanName;
    public const string Source = """^(?:(?:(?:please\s+)?(?:as\s+(?:a|the)\s+base(?:\s+for\s+(?:the|our)\s+new\s+plan)?\s*,?\s+)?(?:(?:we|let['’]s)\s+)?(?:use|using|copy|start\s+from|based\s+on)\s+)?(?:the\s+)?(?:(?<possessivePrevious>(?:last|previous)\s+year['’]s)\s+)?(?:(?<latest>latest|most\s+recent)\s+)?approved\s+(?:fertili[sz]er\s+)?plan"""
        + @"|(?:(?:als\s+grundlage\s+)?(?:nimm|verwende|kopiere)\s+)?(?:den|dem|des)\s+(?:(?<latestGerman>zuletzt)\s+)?(?:genehmigten|freigegebenen)\s+(?:dünge)?plans?)"
        + "(?:" + SourceName + SourceYear + "|(?:" + SourceYear + ")?(?:" + SourceName + ")?)"
        + @"(?:\s+as\s+(?:a|the)\s+base(?:\s+for\s+(?:the|our)\s+new\s+plan)?)?[.!]?$";

    public const string ResumeLead = """(?:for\s+that\s+new\s+fertili[sz]er\s+plan|für\s+diesen\s+neuen\s+düngeplan)\s*(?:[:,]\s*|\s+)""";
    const string NewPlanName = """(?:["“„](?<name>[^"“”„\r\n]{1,120})["“”]|(?<name>[^"“”„\r\n?!;]{1,120}?))""";
    public const string BlankChoice = @"^(?:(?:start\s+)?(?:from\s+)?scratch|(?:a\s+)?blank\s+plan|(?:mit\s+einem\s+)?leeren?\s+plan(?:\s+beginnen)?|von\s+grund\s+auf)"
        + @"(?:\s*,?\s+(?:called|named|namens)\s+" + NewPlanName + @")?[.!]?$";
    public const string TargetName = @"^(?:(?:plan\s+name|planname)\s*:\s*|(?:(?:name|call)\s+(?:it|the\s+(?:new\s+)?plan)|nenne\s+den\s+(?:neuen\s+)?plan)\s+)"
        + NewPlanName + @"[.!]?$";
    public const string TargetNameSuffix = @"\s*,?\s+(?:and\s+(?:name|call)\s+the\s+new\s+plan|und\s+nenne\s+den\s+neuen\s+plan)\s+"
        + ExactPlanName + CreationEnd;
    static readonly Regex TrailingTargetName = new(TargetNameSuffix,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static (string Command, string? Name) SplitTargetName(string instruction)
    {
        var trimmed = instruction.Trim();
        var suffix = TrailingTargetName.Match(trimmed);
        return suffix.Success ? (trimmed[..suffix.Index].TrimEnd(), suffix.Groups["name"].Value.Trim()) : (trimmed, null);
    }

    public const string NumberedChoice = @"^(?:(?:option|auswahl|opción|opção)\s+(?:(?:number|nummer)\s+)?(?<number>[0-9]{1,2}|\p{L}{1,20})"
        + @"|(?:(?:the|die)\s+)?(?<ordinal>[0-9]{1,2}(?:st|nd|rd|th|\.)|[\p{L}-]{1,24})\s+(?:option|one|auswahl))(?:\s*,?\s+(?:please|bitte))?[.!]?$";
    const string NamedChoice = @"^(?:(?:(?:choose|use|select|copy)\s+(?:the\s+)?plan(?:\s+(?:named|called))?|(?:nimm|verwende|wähle|kopiere)\s+(?:den\s+)?plan(?:\s+namens)?)\s+(?<offeredName>[^\r\n?!]{1,120}?)"
        + @"|(?:(?<displayedPosition>[0-9]{1,2})\.\s+)?(?<displayedName>[^\r\n?!]{1,120}?)\s+\((?<displayedYear>[0-9]{4})\))[.!]?$";

    public const string ListSources = @"^\s*¿?(?<list>(?:which\s+approved\s+plans\s+can\s+i\s+use|show\s+(?:me\s+)?(?:the\s+)?approved\s+plans"
        + @"|welche\s+freigegebenen\s+pläne\s+kann\s+ich\s+verwenden|zeige\s+(?:mir\s+)?die\s+freigegebenen\s+pläne"
        + @"|qué\s+planes\s+aprobados\s+puedo\s+usar|quels\s+plans\s+approuvés\s+puis-je\s+utiliser"
        + @"|que\s+planos\s+aprovados\s+posso\s+usar))\s*[.!?]?\s*$";

    public const string BrowsePage = @"^\s*(?:(?:show\s+(?:me\s+)?(?:the\s+)?)?(?<nextPage>next|more)\s+approved\s+plans"
        + @"|(?:show\s+(?:me\s+)?(?:the\s+)?)?(?<previousPage>previous)\s+approved\s+plans"
        + @"|(?<nextPage>weitere|nächste)\s+freigegebene\s+pläne|(?<previousPage>vorherige)\s+freigegebene\s+pläne"
        + @"|(?<nextPage>más)\s+planes\s+aprobados|(?<previousPage>planes\s+aprobados\s+anteriores)"
        + @"|(?<nextPage>autres)\s+plans\s+approuvés|(?<previousPage>plans\s+approuvés\s+précédents)"
        + @"|(?<nextPage>mais)\s+planos\s+aprovados|(?<previousPage>planos\s+aprovados\s+anteriores))\s*[.!?]?\s*$";

    public const string ShortChoice = """^(?:(?:(?:year|in|jahr|im\s+jahr)\s+)?""" + Year
        + """|(?<previous>(?:the\s+)?previous\s+year|last\s+year|(?:das\s+)?vorjahr)|(?<latest>(?:the\s+)?latest(?:\s+approved\s+plan)?|der\s+letzte\s+freigegebene\s+plan))(?:\s+["“„](?<name>[^"“”„\r\n]{1,120})["“”])?[.!]?$"""
        + "|" + NumberedChoice
        + @"|^(?:(?:use\s+)?plan[ -]id\s*[: ]\s*)?(?<planId>[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12})[.!]?$"
        + "|" + NamedChoice + "|" + ListSources + "|" + BrowsePage;

    public const string OpenCreatedPlan = """^\s*(?:(?:please\s+)?(?:open|show\s+me)\s+(?:the|this|my)\s+(?:new|copied|saved)\s+fertili[sz]er\s+plan|(?:bitte\s+)?(?:öffne|zeige(?:\s+mir)?)\s+(?:den|meinen)\s+(?:neuen|kopierten|gespeicherten)\s+düngeplan)\s*[.!?]?\s*$""";
    static readonly Regex OpenCreated = new(
        OpenCreatedPlan + @"|^\s*(?:(?:please\s+)?(?:open|show\s+me)\s+this\s+draft|(?:bitte\s+)?(?:öffne|zeige(?:\s+mir)?)\s+diesen\s+entwurf)\s*[.!?]?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex OpenNamedCreated = new(OpenCreatedPlan,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool OpensCreatedDraft(string question) => question.Length <= 100 && OpenCreated.IsMatch(question);
    public static bool OpensCreatedPlan(string question) => question.Length <= 100 && question.IndexOfAny(['\r', '\n']) < 0
        && OpenNamedCreated.IsMatch(question);

    public static int? ReadChoicePosition(Match choice)
    {
        var number = choice.Groups["number"].Value;
        return int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var numeric) ? numeric
            : AssistantSpokenNumbers.ReadCardinal(number) ?? AssistantSpokenNumbers.ReadOrdinal(choice.Groups["ordinal"].Value);
    }
}
