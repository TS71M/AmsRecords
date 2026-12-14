using static AmsRecords.Products.ProductsDtos;

namespace AmsRecords.Assistant;

public sealed record SupportAssistantMessageDto(
    string Role,
    string Content,
    Guid? FieldPubId = null,
    bool ScopeKnown = false,
    IReadOnlyList<Guid>? EvidenceFieldIds = null,
    IReadOnlyList<AssistantLabEvidenceReferenceDto>? LabEvidence = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? GreenSpeedCourseContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Guid>? DiaryEvidenceFieldIds { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantPlanningHubEvidenceDto>? PlanningHubEvidence { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantRevisionComparisonContextDto? RevisionComparisonContext { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? NitrogenComparisonId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantTaskDefinitionContextDto? TaskDefinitionContext { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantMlsnZoneContextDto? MlsnZoneContext { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantAlternativeBasisReviewDto? AlternativeBasisReview { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantAlternativeShareReviewDto? AlternativeShareReview { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? LinkedAreaSourceContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FieldApplicationContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SnagPhotoContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? MeasurementCourseContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FertilizerProgrammeContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FieldResearchContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PendingFertilizerProgrammeInput { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? WeatherWindowContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? RecordContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool CombinedGreensSoilOnly { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSavedLabReportChoice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingWaterBlendDate { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSavedWaterDeliveryAmount { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSavedLabCourseChoice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSavedTurfCourseChoice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSavedTurfYear { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSavedGreenComparisonDate { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingLabDiaryDate { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingLabDiaryGreen { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingTurfMeasurementChoice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingTurfMeasurementCourse { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingGddCourseChoice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingNutrientReviewArea { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingReportedSoilMethod { get; init; }
    public bool AwaitingReportedSoilMlsnReading { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingReportedWaterConductivity { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingReportedWaterCation { get; init; }
    public bool AwaitingReportedWaterAlkalinity { get; init; }
    public bool AwaitingReportedWaterNitrateAmount { get; init; }
    public bool AwaitingReportedWaterNitrateBasis { get; init; }
    public bool AwaitingReportedWaterNitrateReading { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ProductRateContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? SavedLabReportChoiceNames { get; init; }
}

public sealed record AssistantMlsnZoneContextDto(AssistantPlannerContextDto Planner, string Instruction);
public sealed record AssistantWaterReportDateReviewDto(string BeforeDate, string AfterDate);
public sealed record AssistantWaterReportNumberReviewDto(string Before, string After, IReadOnlyList<AssistantFormChoiceDto> Choices);
public sealed record AssistantTurfCorrectionTimeReviewDto(string Before, string After, IReadOnlyList<string> Times)
{
    internal static AssistantTurfCorrectionTimeReviewDto? ForInstruction(string text, System.Text.RegularExpressions.Match match,
        string separator, IReadOnlyList<string> times, int maximumLength)
    {
        if (times.Count is < 1 or > 40 || match.Groups["clock"].Success) return null;
        var index = match.Groups["clockInsert"].Index;
        var before = text[..index] + separator;
        var after = text[index..];
        return times.All(time => before.Length + time.Length + after.Length <= maximumLength)
            ? new(before, after, times) : null;
    }
}
public sealed record AssistantTurfCorrectionDateReviewDto(string ModuleKey, string Part, string Before, string After, string? DayMonth)
{
    internal static AssistantTurfCorrectionDateReviewDto? ForInstruction(string text, string? culture, string module,
        System.Text.RegularExpressions.Match match, string separator, int maximumLength)
    {
        var day = match.Groups["day"];
        var insert = match.Groups["dayInsert"].Index;
        var dayMonth = day.Success ? AssistantCalendarDates.ReadDayAndMonth(day.Value, culture) : null;
        var before = day.Success ? text[..day.Index] : text[..insert] + separator;
        var after = text[(day.Success ? day.Index + day.Length : insert)..];
        return before.Length + after.Length + (dayMonth?.Length ?? 0) + 10 <= maximumLength
            ? new(module, dayMonth is null ? "date" : "year", before, after, dayMonth) : null;
    }
}
public sealed record AssistantSoilCorrectionReviewDto(string Part, string Before, string After, IReadOnlyList<AssistantFormChoiceDto>? Choices = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DayMonth { get; init; }
}
public sealed record AssistantAlternativeBasisReviewDto(AssistantPlannerContextDto Planner, string FormStamp)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ScheduleStaged { get; init; }
}
public sealed record AssistantAlternativeShareReviewDto(AssistantPlannerContextDto Planner, string FormStamp,
    IReadOnlyList<AssistantAlternativeShareValueDto> Shares);
public sealed record AssistantAlternativeShareValueDto(Guid ProductId, decimal Share);
public sealed record AssistantPlanningHubEvidenceDto(int Year, string Fingerprint);
public sealed record AssistantRevisionComparisonContextDto(Guid? PlanPubId, int? Year);
public sealed record AssistantFrozenSourceContextDto(string Kind, Guid SnapshotId);
public sealed record AssistantTaskDefinitionContextDto(Guid? TaskPubId)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingDuration { get; init; }
}

public sealed record SupportAssistantPageInfoDto(
    string? Area,
    string? Page,
    string? Title,
    string? Intro,
    IReadOnlyList<string> Items,
    string? Url,
    string? BrowserTitle,
    IReadOnlyList<string> VisibleHeadings,
    IReadOnlyList<string> VisibleActions,
    IReadOnlyList<string> FormLabels,
    AssistantFormSnapshotDto? Form = null,
    AssistantNavigationSnapshotDto? Navigation = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? FieldResearchReviewName { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FieldResearchReviewId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantFrozenSourceContextDto? FrozenSourceComparison { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantBoundaryCaptureLocation? BoundaryCapture { get; init; }
}

public sealed record SupportAssistantUserContextDto(
    Guid? UserPubId,
    Guid? IbuPubId,
    string? IbuName,
    IReadOnlyList<string> Roles,
    string? Culture);

public sealed record SupportAssistantKnowledgeSnippetDto(
    string Title,
    string Content,
    string? Source = null);

public static class AssistantClientApps
{
    public const string WebApp = "WebApp";
    public const string AdminApp = "AdminApp";
    public const string MobileApp = "MobileApp";
}

public sealed record SupportAssistantAskRequestDto(
    string Question,
    SupportAssistantPageInfoDto Page,
    SupportAssistantUserContextDto User,
    IReadOnlyList<SupportAssistantKnowledgeSnippetDto> Knowledge,
    IReadOnlyList<SupportAssistantMessageDto> History,
    AssistantContextDto? Context = null,
    IReadOnlyList<string>? SupportedDraftKinds = null,
    AssistantImageDto? Image = null,
    Guid? ActionId = null,
    IReadOnlyList<string>? SupportedActions = null,
    Guid? RequestId = null,
    string? ActionKind = null,
    AssistantContextDto? ActionContext = null,
    bool ReviewBeforeSave = true,
    bool NavigationOnly = false,
    bool FormOnly = false,
    bool PhotoReview = false)
{
    // Reply context only. Access depends on the authenticated user and the workflow's permission checks.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ClientApp { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool PrepareSiteVisit { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SiteVisitCourseContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SiteVisitInspectionReviewId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? CrossFieldCopyContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? MeasurementVoiceContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? UploadedLabVoiceChoiceId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ProductListRecoveryScopeDto? ProductListRecovery { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? GreenSpeedCourseContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? GreenSpeedTargetContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? CuttingHeightTargetContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ClippingVolumeTargetContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? LeafNitrateTargetContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PilotAccessContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ProcurementOrderContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? DiaryEntryContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? DiaryCorrectionContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FieldApplicationTargetContinuationId { get; init; }

    public Guid? FixedSeasonContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SeasonBaseContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PlanProductRemovalContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FertilizerProgrammeContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ProductListColumnsContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? WeatherWindowContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? NitrogenComparisonId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FieldResearchContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? LabSourceContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ProductRateContinuationId { get; init; }
}

// Current request only; never included in history or conversation logging.
public sealed record AssistantImageDto(string Base64)
{
    public const int MaximumReportPdfBytes = 10 * 1024 * 1024;
}

public sealed record SupportAssistantLinkDto(
    string Label,
    string Url,
    string? Description = null,
    bool IsProductMatch = false,
    string? ProductMatchName = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? ProductMatchPackKeys = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ProductEvidencePubId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool IsSiteVisitChange { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool IsSiteVisitSupportingSource { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int SiteVisitPriorityRank { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ProductMatchCompanyName { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? ProductMatchActive { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, string>? ProductMatchNutrientPercentageKeys { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, string>? ProductMatchNutrientGramsPerLitreKeys { get; init; }
    public IReadOnlyDictionary<string, string>? ProductMatchNutrientMilligramsPerLitreKeys { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ProductMatchVerifiedBarcode { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? ProductMatchLabelPackMatches { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ProductMatchLabelPackAndNutrientsAgree { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ProductMatchSameLabelPhoto { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ProductMatchReadout { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? LabResultDate { get; init; }
}

public sealed record AssistantSiteVisitPriorityDto(string Check, string Why);
public sealed record AssistantSiteVisitBriefDto(string Introduction, IReadOnlyList<AssistantSiteVisitPriorityDto> Priorities, string Notes);

public sealed record AssistantRemoteReviewDto(string Kind, Guid? DevicePubId);

public sealed record AssistantCrossFieldCopyReviewDto(Guid SourcePlan, Guid SourceRevision, Guid DestinationField, int Year)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool RequireApprovedSource { get; init; }
}

public sealed record SupportAssistantAskResponseDto(
    string Answer,
    bool EscalationRecommended,
    string? EscalationReason,
    IReadOnlyList<string> SuggestedQuestions,
    IReadOnlyList<SupportAssistantLinkDto> Links,
    IReadOnlyList<CourseAssistantSurfaceDto>? Sources = null,
    bool CanGuideToSurfaces = false,
    AssistantDraftDto? Draft = null,
    AssistantConversationActionDto? Action = null,
    AssistantFormPatchDto? Form = null,
    bool OpenDraftForReview = false,
    string? ReviewUrl = null,
    AssistantNavigationPatchDto? Navigation = null,
    IReadOnlyList<AssistantLabReportSourceDto>? LabReportSources = null,
    IReadOnlyList<AmsRecords.Products.ProductsDtos.ProductWebsiteImportMatchDto>? ProductMatches = null,
    IReadOnlyList<Guid>? EvidenceFieldIds = null,
    IReadOnlyList<AssistantLabEvidenceReferenceDto>? LabEvidence = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ReviewDestination { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AccessDenied { get; init; }

    [JsonIgnore]
    public string? ReviewOutcome { get; init; }

    [JsonIgnore]
    public AssistantReviewReason? ReviewReason { get; init; }

    [JsonIgnore]
    public AssistantCapabilityReview? ReviewCapability { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AmsRecords.ApplicationPlanner.ApplicationPlannerDtos.ApplicationPlanProductRateUnitChangeDto? PlannerProductRateUnit { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ProductPhotoCatalogueLookup { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantSavedLabResultSourceDto>? SavedLabResults { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantGrassObservationSourceDto>? GrassObservations { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantRemoteReviewDto? RemoteReview { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ReviewedFormId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? FrozenNutrientResumeInstruction { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? MeasurementContinuationOriginFieldId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? MeasurementVoiceContinuationId => GreenSpeedTargetContinuationId ?? GreenSpeedCourseContinuationId
        ?? CuttingHeightTargetContinuationId ?? ClippingVolumeTargetContinuationId;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? GreenSpeedCourseContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? MeasurementCourseContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? GreenSpeedTargetContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool IsGreenSpeedBatchContinuation { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? CuttingHeightTargetContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ClippingVolumeTargetContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? LeafNitrateTargetContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PilotAccessContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ProcurementOrderContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FertilizerProgrammeContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PendingFertilizerProgrammeInput { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantFormChoiceDto>? FertilizerProgrammeZoneChoices { get; init; }
    public IReadOnlyList<AssistantFormChoiceDto>? FertilizerProgrammePlanChoices { get; init; }
    public IReadOnlyList<AssistantFormChoiceDto>? FertilizerProgrammeBasisChoices { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantFormChoiceDto>? PilotAccessIbuChoices { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantFormChoiceDto>? PilotAccessModuleChoices { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantFormChoiceDto>? GreenSpeedCourseChoices { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantFormChoiceDto>? GreenSpeedSurfaceChoices { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantFormChoiceDto>? CuttingHeightAreaChoices { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? FertilizerProgrammeOriginalInstruction { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool FertilizerProgrammeRestartRequired { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? RecordContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool CombinedGreensSoilOnly { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? DiaryEntryContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? DiaryEntryOriginFieldId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? DiaryCorrectionContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? WeatherWindowContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FieldResearchContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? LabSourceContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ProductRateContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SnagPhotoContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FieldApplicationContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingProductCatalogueChoice { get; init; }
    public bool AwaitingLabImportCourse { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingProductLabelName { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingProductListRowName { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingAlternativeBasis { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingDiagnosticCondition { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? UnresolvedProductCreationChoices { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? AwaitingProductCreationChoices { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingUploadedLabChoice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSavedLabReportChoice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantFormChoiceDto>? SavedLabReportChoices { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingWaterBlendDate { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSavedWaterDeliveryAmount { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSavedLabCourseChoice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSavedTurfCourseChoice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSavedTurfYear { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSavedGreenComparisonDate { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingLabDiaryDate { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingLabDiaryGreen { get; init; }

    [JsonIgnore]
    public DateOnly? LabDiaryLocalDate { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingTurfMeasurementChoice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingTurfMeasurementCourse { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingGddCourseChoice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingNutrientReviewArea { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingFixedSeasonInput { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantFormChoiceDto>? NutrientReviewAreaChoices { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSeasonBase { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingCrossFieldCopyChoice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantFormChoiceDto>? CrossFieldCopyChoices { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantCrossFieldCopyReviewDto? CrossFieldCopyReview { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SiteVisitCourseContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantFormChoiceDto>? SiteVisitCourseChoices { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SiteVisitInspectionReviewId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingPlanProductRemovalZone { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantSiteVisitBriefDto? SiteVisitBrief { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingReportedSoilMethod { get; init; }
    public bool AwaitingReportedSoilMlsnReading { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingReportedWaterConductivity { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingReportedWaterCation { get; init; }
    public bool AwaitingReportedWaterAlkalinity { get; init; }
    public bool AwaitingReportedWaterNitrateAmount { get; init; }
    public bool AwaitingReportedWaterNitrateBasis { get; init; }
    public bool AwaitingReportedWaterNitrateReading { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? SavedLabReportChoiceNames { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantWaterReportDateReviewDto? WaterReportDateReview { get; init; }
    public AssistantWaterReportNumberReviewDto? WaterReportNumberReview { get; init; }
    public AssistantTurfCorrectionTimeReviewDto? ClippingCorrectionTimeReview { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantTurfCorrectionTimeReviewDto? GreenSpeedCorrectionTimeReview { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantTurfCorrectionDateReviewDto? TurfCorrectionDateReview { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantSoilCorrectionReviewDto? SoilCorrectionReview { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantMlsnZoneContextDto? MlsnZoneContext { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantAlternativeBasisReviewDto? AlternativeBasisReview { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantAlternativeShareReviewDto? AlternativeShareReview { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? LinkedAreaSourceContinuationId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Guid>? DiaryEvidenceFieldIds { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantPlanningHubEvidenceDto>? PlanningHubEvidence { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantRevisionComparisonContextDto? RevisionComparisonContext { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? NitrogenComparisonId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantTaskDefinitionContextDto? TaskDefinitionContext { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssistantDiagnosticReviewSourceDto>? DiagnosticReviewSources { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool OpenDiagnosticReview { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? RefreshProductListId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantProductSiteClarificationDto? ProductSiteClarification { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantProductSiteNameClarificationDto? ProductSiteNameClarification { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingSurfaceBatchArea { get; init; }
}

public sealed record AssistantProductSiteClarificationDto(int Start, int Length, string Site);
public sealed record AssistantProductSiteNameClarificationDto(int Start, int Length);

public sealed record AssistantGrassObservationSourceDto(Guid FieldPubId, Guid AreaPubId, Guid? SurfacePubId,
    Guid ObservationPubId, string Mode, string Label)
{
    public bool Matches(AmsRecords.GrassSpecies.GrassRecognition.Observation observation)
        => observation.PubId == ObservationPubId && observation.FieldPubId == FieldPubId && observation.AreaPubId == AreaPubId
            && observation.SurfacePubId == SurfacePubId && observation.Mode == Mode;
}

public sealed record AssistantDiagnosticReviewSourceDto(Guid FieldPubId, Guid DiagnosticRequestPubId,
    string FieldName, string? SurfaceName, string DiagnosisTitle, DateTime OccurredAtUtc);

public sealed record AssistantLabEvidenceReferenceDto(Guid FieldPubId, string Tool,
    Guid? ResultPubId = null, Guid? DocumentPubId = null, string? Label = null)
{
    public Guid? AnalytePubId { get; init; }
    public string? WaterResultCode { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AllWaterParameters { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantSoilTimelineReferenceDto? SoilTimeline { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantWaterTimelineReferenceDto? WaterTimeline { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantWaterFootprintReferenceDto? WaterFootprint { get; init; }
}

public sealed record AssistantWaterTimelineReferenceDto(string Title, string ResultCode, DateOnly? From, DateOnly? To);
public sealed record AssistantWaterFootprintReferenceDto(Guid? SurfaceId, Guid? AreaId);

public sealed record AssistantSoilTimelineReferenceDto(Guid AreaId, Guid? SurfaceId, int? Hole,
    string? Method, DateOnly? From, DateOnly? To, AssistantSoilChartContextDto? Chart);

public sealed record AssistantLabReportSourceDto(Guid DocumentPubId, Guid FieldPubId, string FileName,
    string MimeType, int ByteLength, int PageNumber, int PageCount);

public sealed record AssistantSavedLabResultSourceDto(Guid FieldPubId, Guid ResultPubId, bool IsWater, string Label)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? LabResultDate { get; init; }
    public const string MobileSoilPage = "SavedSoilTestResult";
    public const string MobileWaterPage = "SavedWaterTestResult";
}

public static class AssistantActionKinds
{
    public const string CreateProduct = "create_product";
    public const string ConvertProductRate = "convert_product_rate";
    public const string RecordMeasurement = "record_measurement";
    public const string ReviewDollarSpotDewRemoval = "review_dollar_spot_dew_removal";
    public const string ReviewSnagAssignment = "review_snag_assignment";
    public const string ReviewSnagLocation = "review_snag_location";
    public const string ReviewSnagPhoto = "review_snag_photo";
    public const string ReviewMeasurementCourse = "review_measurement_course";
    public const string ReviewSiteVisit = "review_site_visit";
    public const string ReviewDiaryCorrection = "review_diary_correction";
    public const string ReviewFertilizerProgramme = "review_fertilizer_programme";
    public const string FillForm = "fill_form";
    public const string Navigate = "navigate";
    public const string ImportLab = "import_lab";
    public const string AppendSoilImportReading = "append_soil_import_reading";
    public const string AppendWaterImportReading = "append_water_import_reading";
    public const string ViewLabReport = "view_lab_report";
    public const string ViewProduct = "view_product";
    public const string ViewDiagnosticReview = "view_diagnostic_review";
}

// Opaque, user-bound continuation. This is never an authorization grant.
public sealed record AssistantConversationActionDto(Guid Id, string Kind, string Status, Guid? CreatedRecordPubId = null)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AssistantContextDto? ResumeContext { get; init; }
}

public sealed record SupportAssistantLogDto(
    Guid PubId,
    DateTime AskedUtc,
    string Question,
    string Answer,
    string? PageTitle,
    string? PageArea,
    string? PageRoute,
    string? Url,
    bool EscalationRecommended,
    string? EscalationReason,
    string? Culture);

// Client context is a scope request, never an authorization grant. User identity comes from authentication.
public sealed record AssistantContextDto(
    Guid? SelectedFieldId = null,
    Guid? SelectedSurfaceId = null,
    int? SelectedHole = null,
    Guid? HistoryFieldId = null,
    AssistantDeviceLocationDto? DeviceLocation = null,
    DateOnly? AnalysisFrom = null,
    DateOnly? AnalysisTo = null,
    int? UtcOffsetMinutes = null,
    AssistantPlannerContextDto? Planner = null,
    Guid? SelectedAreaId = null,
    string? SoilMethodCode = null, string? TimeZoneId = null,
    bool UseCurrentMeasurementSelection = false)
{
    public AssistantLabReportPageContextDto? LabReportPage { get; init; }
    public Guid? LabResultPubId { get; init; }
    public Guid? SelectedProductPubId { get; init; }
    public AssistantTdrChartContextDto? TdrChart { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantClippingChartContextDto? ClippingChart { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantSoilChartContextDto? SoilChart { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantIrrigationDesignContextDto? IrrigationDesign { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AssistantWeatherLocationContextDto? WeatherLocation { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? SelectedSnagPubId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? GtsAsOfDate { get; init; }
}

public sealed record AssistantWeatherLocationContextDto(Guid? LocationPubId);

public sealed record AssistantLabReportPageContextDto(Guid DocumentPubId, int PageNumber);

public sealed record AssistantTdrChartContextDto(
    [property: JsonRequired] DateOnly FromDayUtc,
    [property: JsonRequired] DateOnly ToDayUtc,
    Guid? SurfacePubId = null,
    Guid? SessionId = null);

public sealed record AssistantClippingChartContextDto(
    [property: JsonRequired] DateOnly FromDayUtc,
    [property: JsonRequired] DateOnly ToDayUtc,
    Guid? AreaPubId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Lib.Enums.Units? YieldVolumeUnit = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Lib.Enums.Units? YieldAreaUnit = null);

public sealed record AssistantSoilChartContextDto(
    [property: JsonRequired] IReadOnlyList<Guid> VisibleAnalytePubIds,
    Guid? ThresholdAnalytePubId = null);

public sealed record AssistantIrrigationDesignContextDto(Guid SurfacePubId, IReadOnlyList<Guid> ScenarioPubIds)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PreviewToken { get; init; }
}

public sealed record AssistantPlannerContextDto(int? Year = null, Guid? PlanPubId = null,
    Guid? RevisionPubId = null, Guid? ZonePubId = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FixedSeasonReviewId { get; init; }
}

// Advisory match calculated on the device. Never conveys permission or raw coordinates.
public sealed record AssistantDeviceLocationDto(Guid NearbySurfaceId, DateTimeOffset CapturedAtUtc);
