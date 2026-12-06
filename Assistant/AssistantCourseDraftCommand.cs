using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.Assistant;

public static class AssistantCourseDraftCommand
{
    public const string ReferencePattern = @"^(?:for that course draft|für diesen Golfplatzentwurf)(?:[ \t]*[,:][ \t]*|[ \t]+)(?<detail>[^\r\n]+)$";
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

    public static string? ReadReferencedDetail(string question)
    {
        var match = Regex.Match(question.Trim(), ReferencePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? match.Groups["detail"].Value.Trim() : null;
    }
}
