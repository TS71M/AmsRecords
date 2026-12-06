namespace AmsRecords.ApplicationPlanner;

/// <summary>A later rejection cannot disprove an earlier uncertain commit.</summary>
public static class PlannerSubmissionOutcome
{
    public static bool RetainPending(bool previouslyPending, int failedStatusCode)
        => previouslyPending || failedStatusCode is not (400 or 401 or 403 or 404 or 409 or 422);
}
