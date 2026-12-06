using System.Text.RegularExpressions;
using static AmsRecords.Assistant.AssistantDollarSpotObservationDraftDto;

namespace AmsRecords.Assistant;

public static class AssistantDollarSpotObservationCommand
{
    public static readonly string CommandLead = """
        ^\s*(?:(?:(?:please\s+)?(?:record|log|enter)\s+)?today['’]s\s+dollar[- ]spot\s+(?:check|observations?)
        |(?:(?:bitte\s+)?(?:erfasse|protokolliere)\s+(?:die\s+)?)?heutige\s+dollar[- ]spot[- ](?:kontrolle|beobachtungen?))
        (?:\s+(?:(?:for|at|on)\s+(?:the\s+)?course|für\s+(?:die\s+)?anlage|auf\s+(?:der\s+)?anlage)\s+["“„](?<course>[^"“”„\r\n]{1,100})["“”])?\s*:\s*(?=\S)
        """.ReplaceLineEndings("");

    const RegexOptions Words = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Lead = new(CommandLead, Words);
    public const string ReplyLead = @"^\s*(?:for that dollar[- ]spot check|für diese dollar[- ]spot[- ]kontrolle)(?:\s*[,–:]\s*|\s+)";
    public const string ShortReplyPattern = @"^\s*(?:present|absent|not\s+(?:checked|observed|inspected|assessed|seen)|vorhanden|nicht\s+(?:vorhanden|beobachtet|festgestellt|geprüft|kontrolliert))\s*[.!]?\s*$";
    public const string ConfirmationPrompt = "Confirm the Dollar Spot finding";
    static readonly Regex Reply = new(ReplyLead, Words);
    static readonly string[] Findings = ["mycelium", "lesions", "expansion", "drySpot"];
    static readonly Regex Finding = new(
        """
        \A(?:(?<negated>no|kein(?:e|en)?)\s+)?(?:(?<mycelium>(?:morning\s+)?mycelium|(?:morgendliches\s+)?myzel)
        |(?<lesions>(?:leaf\s+)?lesions?|blattläsion(?:en)?)
        |(?<expansion>(?:active\s+)?expansion|(?:aktive\s+)?ausbreitung)
        |(?<drySpot>localized\s+dry\s+spot|lds|(?:water\s+repellency|hydrophobicity|hydrophobie)))
        (?:(?:\s*[:=]\s*|\s+(?:(?:was|were|war|waren)\s+)?)(?<status>present|absent|observed|seen|not\s+(?:seen|observed|checked|inspected|assessed)|vorhanden|beobachtet|festgestellt|nicht\s+(?:vorhanden|beobachtet|festgestellt|geprüft|kontrolliert)))?\z
        """.ReplaceLineEndings(""), Words);

    public sealed record Instruction(string? Course, AssistantDollarSpotObservationDraftDto Observation,
        IReadOnlyList<string> ConflictingFindings);
    public sealed record FindingAnswer(string Finding, string? Status);

    public static bool IsRequest(string question) => Lead.IsMatch(question);
    public static bool IsReply(string question) => Reply.IsMatch(question);

    public static string? ReadShortReply(string question)
    {
        if (!Regex.IsMatch(question, ShortReplyPattern, Words)) return null;
        return ReadStatus(Regex.Replace(question.Trim().TrimEnd('.', '!').Trim().ToLowerInvariant(), @"\s+", " "), false);
    }

    public static FindingAnswer? ReadReply(string question)
    {
        var prefix = Reply.Match(question);
        return prefix.Success ? ReadFinding(question[prefix.Length..].Trim().TrimEnd('.')) : null;
    }

    public static Instruction? Read(string question)
    {
        var lead = Lead.Match(question);
        if (!lead.Success) return null;
        var course = lead.Groups["course"].Success ? lead.Groups["course"].Value.Trim() : null;
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var conflicts = new HashSet<string>(StringComparer.Ordinal);
        var details = question[lead.Length..].Trim().TrimEnd('.');
        foreach (var item in Regex.Split(details, @"\s*[,;\r\n]+\s*(?:(?:and|und)\s+)?|\s+(?:and|und)\s+", Words))
        {
            if (Regex.IsMatch(item, @"\A(?:no\s+symptoms(?:\s+(?:observed|seen))?|keine\s+symptome(?:\s+(?:beobachtet|festgestellt))?)\z", Words))
            {
                Set("mycelium", Absent);
                Set("lesions", Absent);
                Set("expansion", Absent);
                continue;
            }
            if (ReadFinding(item.Trim()) is not { } finding) return null;
            Set(finding.Finding, finding.Status);
        }
        foreach (var conflict in conflicts) values.Remove(conflict);
        return new(course, new(values.GetValueOrDefault("mycelium"), values.GetValueOrDefault("lesions"),
            values.GetValueOrDefault("expansion"), values.GetValueOrDefault("drySpot")), Findings.Where(conflicts.Contains).ToArray());

        void Set(string key, string? value)
        {
            if (value is null || !values.TryAdd(key, value) && values[key] != value) conflicts.Add(key);
        }
    }

    static FindingAnswer? ReadFinding(string text)
    {
        var finding = Finding.Match(text);
        if (!finding.Success) return null;
        var field = Findings.Single(key => finding.Groups[key].Success);
        var status = Regex.Replace(finding.Groups["status"].Value.ToLowerInvariant(), @"\s+", " ");
        var negated = finding.Groups["negated"].Success;
        var value = ReadStatus(status, negated);
        if (value is null) return null;
        if (negated && status.Length > 0) return new(field, value == Present ? Absent : null);
        return new(field, value);
    }

    static string? ReadStatus(string status, bool negated)
        => status switch
        {
            "absent" or "not seen" or "not observed" or "nicht vorhanden" or "nicht beobachtet" or "nicht festgestellt" => Absent,
            "not checked" or "not inspected" or "not assessed" or "nicht geprüft" or "nicht kontrolliert" => NotChecked,
            "" when negated => Absent,
            "" => null,
            _ => Present
        };
}
