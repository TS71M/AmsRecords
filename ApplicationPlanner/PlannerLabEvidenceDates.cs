namespace AmsRecords.ApplicationPlanner;

public static class PlannerLabEvidenceDates
{
    // Soil and water report dates are stored as UTC calendar dates.
    public static DateTime SeasonStart(int year) => new(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static DateTime SoilCaptureThrough(int year, DateTime captureTime)
    {
        var start = SeasonStart(year);
        return captureTime < start ? captureTime : start.AddTicks(-1);
    }

    public static ApplicationPlanningEvidenceDto ForSeason(ApplicationPlanningEvidenceDto evidence, int year)
    {
        var start = SeasonStart(year);
        return evidence with {
            Areas = evidence.Areas.OfType<PlanningAreaEvidenceDto>().Select(area => area with {
                SoilTests = (area.SoilTests ?? []).OfType<PlanningSoilEvidenceDto>()
                    .Where(test => test.SampleDate < start).ToArray()
            }).ToArray(),
            WaterTests = evidence.WaterTests?.OfType<PlanningWaterEvidenceDto>()
                .Where(test => (test.SampleDate ?? test.ReportDate) < start).ToArray()
        };
    }
}
