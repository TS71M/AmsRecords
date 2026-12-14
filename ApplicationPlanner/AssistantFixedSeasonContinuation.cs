using System.Text.RegularExpressions;
using AmsRecords.Assistant;

namespace AmsRecords.ApplicationPlanner;

public static class AssistantFixedSeasonContinuation
{
    public const string ResumeAfterCapture = "Back to the seasonal schedule: continue.";

    public static SupportAssistantAskRequestDto? AfterCapture(AssistantFertilizerProductAdditionDto capture, Guid field, string culture)
        => capture is { IsSeasonalScheduleCapture: true, SeasonalScheduleContinuationId: { } continuation } && continuation != Guid.Empty
            ? new(ResumeAfterCapture, new(null, null, null, null, [], null, null, [], [], []),
                new(null, null, null, [], culture), [], [],
                new(field, Planner: new(capture.Year, capture.PlanPubId, capture.RevisionPubId)),
                SupportedDraftKinds: [AssistantDraftKinds.FertilizerFixedSeason]) { FixedSeasonContinuationId = continuation }
            : null;

    public static AssistantDraftDto? CapturedReview(SupportAssistantAskResponseDto? response, AssistantFertilizerProductAdditionDto capture,
        Guid field, Guid captured)
        => captured != Guid.Empty && response is {
            OpenDraftForReview: true, Draft: { Kind: AssistantDraftKinds.FertilizerFixedSeason, Fertilizer: { FixedProgramme: not null, Season: not null } schedule } draft
        } && draft.Id != Guid.Empty && draft.FieldPubId == field && schedule.Year == capture.Year
            && schedule.PlanPubId == capture.PlanPubId && schedule.RevisionPubId == capture.RevisionPubId
            && schedule.ProductSnapshotPubId == captured && schedule.ZonePubId != Guid.Empty ? draft : null;

    public const string ReplyPattern = @"^(?:(?:back\s+to|for)\s+(?:the\s+)?seasonal\s+(?:schedule|programme|program)|(?:zurück\s+zum|für\s+den)\s+Saisonplan|volver\s+al\s+programa\s+de\s+la\s+temporada|retour\s+au\s+calendrier\s+de\s+la\s+saison|voltar\s+ao\s+calendário\s+da\s+época)\s*[:,]\s*(?<answer>.+)$";
    public const string ProductChangePattern = @"^(?:(?:please\s+)?(?:change|switch)\s+the\s+product\s+in\s+(?:this|the)\s+seasonal\s+(?:schedule|programme|program)\s+to"
        + @"|(?:bitte\s+)?(?:ändere|wechsle)\s+das\s+Produkt\s+in\s+diesem\s+Saisonplan\s+(?:auf|zu))\s+(?<product>[^\r\n;!?]{1,150}?)\s*[.!]?$";
    public const string EnglishWindowChangeLead = @"(?:(?:please|bitte)\s+)?change\s+(?:the|this)\s+seasonal\s+window(?:\s+to\s+|\s*:\s*)";
    public const string GermanWindowChangeLead = @"(?:(?:please|bitte)\s+)?ändere\s+(?:das|dieses)\s+Saisonfenster(?:\s+auf\s+|\s*:\s*)";
    public const string ReviewChangePattern = ProductChangePattern
        + @"|^(?:" + EnglishWindowChangeLead + "|" + GermanWindowChangeLead + @")[^\r\n]{1,270}$";
    static readonly Regex Reply = new(ReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex ProductChange = new(ProductChangePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex ReviewChange = new(ReviewChangePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool ChangesOpenReview(string question)
        => question.Length <= 300 && question.IndexOfAny(['\r', '\n']) < 0
            && !PlannerAlternativeScheduleCommand.ReferencesAttachment(question) && ReviewChange.IsMatch(question.Trim());

    public static string? ReadProductChange(string question)
    {
        if (question.Length > 300 || PlannerAlternativeScheduleCommand.ReferencesAttachment(question)) return null;
        var name = ProductChange.Match(question.Trim()).Groups["product"].Value.Trim().Trim('"', '“', '”', '„').Trim();
        return name.Length > 0 ? name : null;
    }

    public static string? Read(string question)
    {
        var text = question.Trim();
        if (text.Length is 0 or > 650 || text.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Reply.Match(text);
        return match.Success ? match.Groups["answer"].Value.Trim() : null;
    }
}
