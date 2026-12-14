using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.Assistant;

public static class AssistantCourseDraftCommand
{
    public const string ReferencePattern = @"^(?:for that course draft|für diesen Golfplatzentwurf)(?:[ \t]*[,:][ \t]*|[ \t]+)(?<detail>[^\r\n]+)$";
    public const string BareResearchWebsite = @"(?:[\p{L}\p{N}-]+\.)+[\p{L}][\p{L}\p{N}-]+(?:[/?#]\S*?)?";
    public const string ResearchWebsiteLabel = @"(?:(?:the\s+|die\s+)?(?:official\s+|offizielle\s+)?(?:website|webseite)(?:\s*:\s*|\s+(?:is|ist|lautet)\s+))";
    public const string ResearchLocationLead = @"(?:(?:actually|tatsächlich)\s*,?\s*)?(?:"
        + @"(?:(?:(?:it['’]s|it is|the (?:golf )?course is)(?:\s+located)?|(?:der (?:golf)?platz|er)\s+(?:liegt|befindet sich)"
        + @"|located|liegt|befindet sich|(?:use\s+)?the\s+one|(?:(?:nimm|verwende)\s+)?(?:den|der)\s+(?:golf)?platz)\s+)?(?:in|near|bei|nahe)\s+"
        + @"|(?:(?:the|der|die)\s+)?(?:town|city|ort|stadt)(?:\s*:\s*|\s+(?:is|ist|heißt|lautet)\s+))";
    public const string ResearchLocationReplyPattern = "^(?:" + ResearchLocationLead + @"[^?\r\n]{1,275}|"
        + ResearchWebsiteLabel + @"?(?:https?://\S+|" + BareResearchWebsite + @")[.!]?)$";
    public const string HoleNumberPattern = @"[+-]?[0-9]+(?:[.,][0-9]+)?";
    public const string HoleQuantityPattern = @"(?:" + HoleNumberPattern + "|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    public const string EnglishCreation = @"(?:(?:can|could|would)[ \t]+you[ \t]+)?(?:please[ ,\t]+)?(?:create|add)\s+(?:(?:me|us)\s+)?(?:a\s+)?(?:new\s+)?(?:"
        + HoleQuantityPattern + @"[-‑]hole\s+)?golf\s+course";
    public const string GermanCreation = @"(?:bitte\s+)?erstelle\s+(?:mir\s+)?(?:einen\s+)?(?:neuen\s+)?(?:"
        + HoleQuantityPattern + @"[-‑]loch[-‑ ]\s*)?golfplatz";

    public const string FileReferencePattern =
        @"\b(?:(?:attached|uploaded|(?:from|using|with|based on|use|inspect|see|look at)\s+(?:this|the|my|our))\s+(?:map|survey|site plan|screenshot|file)"
        + @"|(?:(?:angehängt|hochgeladen)\w*|(?:aus|mit|anhand|verwende|nutze|prüfe)\s+(?:diese[snmr]?|d(?:em|er|ie|as|en)))\s+(?:karte|lageplan|vermessung|screenshot|datei))\b";

    public const string CreationCommandPattern = "^(?:" + EnglishCreation + "|" + GermanCreation
        + @")(?=$|[ \t.,;!?])[^\r\n?]*\??$";

    public static bool IsCreationCommand(string question) => Regex.IsMatch(question.Trim(), CreationCommandPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool ReferencesFile(string question) => Regex.IsMatch(question, FileReferencePattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool IsResearchLocationReply(string question) => question.Length <= 300
        && Regex.IsMatch(question.Trim(), ResearchLocationReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    public static string? ReadReferencedDetail(string question)
    {
        var match = Regex.Match(question.Trim(), ReferencePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? match.Groups["detail"].Value.Trim() : null;
    }
}
