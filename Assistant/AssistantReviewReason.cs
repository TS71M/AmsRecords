namespace AmsRecords.Assistant;

public enum AssistantReviewReason
{
    ScheduledPilotStart,
    PilotInstructionClassification,
    PilotAvailabilityRead,
    NutrientPlanIdentityRead,
    NutrientZoneReportRead,
    NutrientSeasonOverviewRead,
    NutrientReportScopeMismatch,
    TdrChartRead,
    TdrChartScopeMismatch,
    ProductRateStorageUnavailable,
    ProductRateReceiptInvalid,
    ProductRateSaveUnconfirmed
}
