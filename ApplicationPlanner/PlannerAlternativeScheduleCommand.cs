using System.Text.RegularExpressions;
using AmsRecords.Assistant;

namespace AmsRecords.ApplicationPlanner;

public static class PlannerAlternativeScheduleCommand
{
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    public const string ReplacementPattern = @"^\s*(?:(?:please|bitte)\s+)?(?:replace|ersetze)\s+(?<old>[^;!?\r\n]+?)\s+(?:with|durch)\s+(?<new>[^;!?\r\n]+?)\s+(?:in\s+this\s+alternative|in\s+dieser\s+alternative)\s*[.!]?\s*$";
    static readonly Regex ReplaceProduct = new(ReplacementPattern, Options, TimeSpan.FromMilliseconds(100));
    public const string SharesPattern = @"^\s*(?:(?:please|bitte)\s+)?(?:set\s+(?:the\s+)?nitrogen\s+shares\s+in\s+this\s+alternative\s+to|setze\s+(?:die\s+)?stickstoffanteile\s+in\s+dieser\s+alternative\s+auf)\s+";
    public const string ShareReplyPrefix = @"^\s*(?:for those nitrogen shares|für diese stickstoffanteile)\s*[,;:]\s*";
    public const string ShortShareReply = @"^\s*(?:[0-9]{1,3}(?:[.,][0-9]{1,6})?|[\p{L}]+(?:[ -]+[\p{L}]+){0,8})\s*(?:%|percent|prozent)\s*[.!]?\s*$";
    static readonly Regex SharesLead = new(SharesPattern, Options, TimeSpan.FromMilliseconds(100));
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

    public static (string OldName, string NewName)? ReadReplacement(string question)
    {
        if (question.Length > 360 || ReplaceProduct.Match(question) is not { Success: true } match) return null;
        var oldName = ProductName("old");
        var newName = ProductName("new");
        return oldName.Length is > 0 and <= 150 && newName.Length is > 0 and <= 150 ? (oldName, newName) : null;

        string ProductName(string group) => match.Groups[group].Value.Trim().Trim('"', '“', '”', '„').Trim();
    }

    public static bool MatchesEdit(string question) => ReadExplicitBasis(question) is not null || ReadBasisOption(question) is not null || Regex.IsMatch(question,
        """
        ^\s*(?:(?:please|bitte)\s+)?
        (?:(?:change|switch)(?:\s+(?:this|the|my|our)\s+(?:existing\s+)?(?:gp\s+)?(?:programme|program|schedule))?\s+(?:from|to)\s+
            |(?:wechsle|ändere)\s+(?:von|auf)\s+
            |(?:use|set|apply|schedule|verwende|dünge|make\s+it)\s+)?
        (?: weekly|fortnightly|every\s+|wöchentlich|zweiwöchentlich|vierzehntägig|alle\s+
            |(?:make|create|prepare|draft)\s+(?:(?:an?|the)\s+)?(?:weekly|fortnightly|every\s+[^.!?]+)\s+(?:fertili[sz]er\s+)?alternative\b
            |(?:erstelle|entwirf)\s+(?:eine\s+)?(?:wöchentlich|zweiwöchentlich|vierzehntägig)e\s+(?:dünge)?alternative\b
            |(?:gp\s+|growth\s+potential\s+)?cutoff|gp[ -]grenze
            |(?:skip\s+applications|no\s+nitrogen|keine\s+anwendungen|kein\s+stickstoff)\s+
            |(?:from|von|vom)\s+|(?:the\s+)?date\s+range
            |(?:keep|preserve|behalte)\s+|annual\s+nitrogen|(?:total\s+)?nitrogen\s+per\s+year|jahresstickstoff|four-week|jährlich|vier[- ]wochen
            |stock\s+first|find\s+(?:a\s+cheaper\s+alternative|cheaper\s+purchases)|zuerst\s+den\s+lagerbestand)
        """, Options | RegexOptions.IgnorePatternWhitespace);

    public static string? ReadExplicitBasis(string question)
    {
        var answer = Regex.Replace(question.Trim().TrimEnd('.', '!').TrimEnd(), @"(?:,?\s+(?:please|bitte))$", "", Options);
        answer = Regex.Replace(answer, @"\A(?:(?:please|bitte|i\s+want\s+to|i['’]d\s+like\s+to)\s+)", "", Options);
        const string choice = @"\A(?:(?:keep|preserve|use)\s+)?(?:(?:the|same)\s+)*";
        if (Regex.IsMatch(answer, choice + @"(?:(?:annual|yearly)\s+(?:(?:nitrogen|N)(?:\s+total)?|total(?:\s+(?:of\s+)?(?:nitrogen|N))?)|(?:total\s+)?(?:nitrogen|N)\s+per\s+year|jahresstickstoff(?:menge)?)\z", Options))
            return "preserve_annual";
        if (Regex.IsMatch(answer, choice + @"(?:(?:four|4)[\s-]+week\s+(?:(?:nitrogen|N)\s+)?reference|vier[\s-]*wochen[\s-]*(?:stickstoff[\s-]*)?referenz)\z", Options))
            return "four_week_reference";
        return null;
    }

    public static string? ReadBasisOption(string question)
    {
        var answer = question.Trim().TrimEnd('.', '!', '?').TrimEnd();
        var option = Regex.Match(answer,
            @"\A(?:(?:(?:the|die)\s+)?(?:(?<annual>first|1st|erste)|(?:second|2nd|zweite))(?:\s+(?:one|option|choice|möglichkeit))?|(?<annual>per year|pro jahr))"
            + @"(?:,?\s+(?:please|bitte))?\z", Options);
        return !option.Success ? null : option.Groups["annual"].Success ? "preserve_annual" : "four_week_reference";
    }

    public static IReadOnlyList<SupportAssistantMessageDto> FollowUpHistory(IReadOnlyList<SupportAssistantMessageDto> history, Guid? field)
        => field.HasValue && history.Count >= 2
            && history[^2] is { Role: "user", ScopeKnown: true } instruction && instruction.FieldPubId == field
            && history[^1] is { Role: "assistant", ScopeKnown: true } reply && reply.FieldPubId == field
            ? [new("user", instruction.Content, field, true), new("assistant", reply.Content, field, true) { AlternativeBasisReview = reply.AlternativeBasisReview }]
            : [];
}
