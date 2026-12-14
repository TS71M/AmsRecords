using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.Assistant;

public static class AssistantLabAdviceDiaryCommand
{
    const string QuotedTitle = @"[""“„](?<title>[^""“”\r\n]{1,180})[""“”]";
    const string Date = @"(?:\d{4}-\d{2}-\d{2}|\d{1,2}\.\d{1,2}\.\d{4}|today|yesterday|heute|gestern)";
    public const string DateReplyPattern = @"^\s*(?:(?<explicit>lab\s+diary\s+date|labortagebuch[ -]datum)(?:\s*[:=]\s*|\s+))?(?<day>" + Date + @")\s*[.!]?\s*$";
    public const string DateQuestion = "Give one valid date for the diary note. You can reply “Lab diary date: 2026-11-18”.";
    public const string SoilTools = "soil_analysis|soil_timeline|" + AssistantSavedLabAdviceCommand.SoilComparisonTool
        + "|" + AssistantSavedLabAdviceCommand.SoilSurfaceComparisonTool;
    public const string WaterTools = "water_analysis|water_timeline|" + AssistantSavedLabAdviceCommand.WaterComparisonTool;
    const string GreenNumber = @"(?:[0-9]{1,3}|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    public const string GreenReplyPattern = @"^\s*(?:lab\s+diary\s+green|labortagebuch[ -]grün)(?:\s*[:=]\s*|\s+)(?<green>" + GreenNumber + @")\s*[.!]?\s*$";
    public const string GreenQuestion = "I could not identify one matching green on the original course. Reply “Lab diary green: 7” with the correct number.";
    public const string Pattern = @"^\s*(?:(?:(?:can|could|would)\s+you\s+)?(?:please\s+)?(?:add|copy|put|record|save|log)\s+"
        + @"(?:(?<immediate>(?:this|that|it)(?:\s+advice)?|your\s+advice)|(?:the|those|these|that|your)\s+(?:(?<earlier>earlier|previous)\s+)?"
        + @"(?:(?:lab(?:oratory)?|(?<soil>soil)|(?<water>(?:irrigation\s+)?water))\s+(?:recommendations|advice)|recommendations))\s+"
        + @"(?:(?:to|in|into)\s+(?:the|my|our|(?<possessiveDay>today|yesterday)['’]s)\s+(?:field\s+)?diary|as\s+a\s+(?:field\s+)?diary\s+note)"
        + @"|(?:(?:bitte\s+)?(?:übernimm|kopiere|speichere)\s+|(?:kannst|könntest|würdest)\s+du\s+(?:bitte\s+)?)"
        + @"(?:(?<immediateGerman>das|dies)|(?:die|diese)\s+(?:(?<earlierGerman>früheren|vorherigen)\s+)?(?:labor|(?<soilGerman>boden)[ -]?|(?<waterGerman>(?:bewässerungs)?wasser)[ -]?)?empfehlungen)\s+"
        + @"(?:ins|im)\s+tagebuch(?:\s+(?:übernehmen|kopieren|speichern))?)"
        + @"(?:\s+(?:titled|with\s+the\s+title|mit\s+(?:dem\s+)?titel)\s+" + QuotedTitle + @")?"
        + @"(?:\s+(?:on|for|am|für(?:\s+den)?)\s+(?<day>" + Date + @"))?"
        + @"(?:\s+(?:for\s+green|für\s+grün)\s+(?<green>" + GreenNumber + @"))?\s*[.!?]?\s*$";

    static readonly Regex Instruction = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));
    static readonly Regex DateAnswer = new(DateReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));
    static readonly Regex GreenAnswer = new(GreenReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public readonly record struct Copy(bool Earlier, string? Title, string? Date, string? PossessiveDate, string? Family, int? Green = null);

    static readonly string[] SoilEvidenceTools = SoilTools.Split('|');
    static readonly string[] WaterEvidenceTools = WaterTools.Split('|');

    public static string? EvidenceFamily(string tool) => SoilEvidenceTools.Contains(tool) ? "soil_analysis"
        : WaterEvidenceTools.Contains(tool) ? "water_analysis" : null;

    public static SupportAssistantMessageDto? SelectSource(IReadOnlyList<SupportAssistantMessageDto> history, Copy copy)
    {
        if (copy is { Earlier: true, Family: { } namedFamily })
        {
            var singleFamily = history.LastOrDefault(message => message.Role == "assistant"
                && message.LabEvidence is { Count: > 0 } evidence
                && evidence.All(report => EvidenceFamily(report.Tool) == namedFamily));
            if (singleFamily is not null) return singleFamily;
        }
        return history.LastOrDefault(message => message.Role == "assistant" && (copy.Family is { } family
            ? message.LabEvidence?.Any(report => EvidenceFamily(report.Tool) == family) == true
            : !copy.Earlier || message.LabEvidence is { Count: > 0 }));
    }

    public static (string Day, bool Explicit)? ReadDateReply(string question)
        => question.Length <= 90 && DateAnswer.Match(question) is { Success: true } match
            ? (match.Groups["day"].Value, match.Groups["explicit"].Success) : null;

    public static int? ReadGreenReply(string question)
        => question.Length <= 90 && GreenAnswer.Match(question) is { Success: true } match
            ? ReadGreen(match.Groups["green"].Value) : null;

    static int ReadGreen(string value)
        => int.TryParse(value, out var number) ? number : AssistantSpokenNumbers.ReadCardinalPhrase(value) ?? 0;

    public static Copy? Read(string question, bool followsLabReply = false)
    {
        if (question.Length > 420 || Instruction.Match(question) is not { Success: true } match)
            return null;
        if (!followsLabReply && (match.Groups["immediate"].Success || match.Groups["immediateGerman"].Success))
            return null;
        var family = match.Groups["soil"].Success || match.Groups["soilGerman"].Success ? "soil_analysis"
            : match.Groups["water"].Success || match.Groups["waterGerman"].Success ? "water_analysis" : null;
        var green = Value("green");
        return new(match.Groups["earlier"].Success || match.Groups["earlierGerman"].Success,
            Value("title"), Value("day"), Value("possessiveDay"), family,
            green is null ? null : ReadGreen(green));

        string? Value(string group) => match.Groups[group].Success ? match.Groups[group].Value.Trim() : null;
    }

    public static Copy? ReadRequest(SupportAssistantAskRequestDto request)
    {
        var history = request.History;
        var end = history.Count;
        if (end > 0 && history[end - 1] is { Role: "user" } current && current.Content == request.Question) end--;
        var followsLabReply = end > 0 && history[end - 1] is { Role: "assistant", ScopeKnown: true, LabEvidence: { Count: > 0 } };
        return Read(request.Question, followsLabReply);
    }
}
