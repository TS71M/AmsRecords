using AmsRecords.Assistant;
using Lib.Planning;
using static AmsRecords.ApplicationPlanner.ApplicationPlannerDtos;

namespace AmsRecords.ApplicationPlanner;

public sealed record PlannerZoneProductReview(SaveApplicationPlanGridDto Command, string ZoneName,
    IReadOnlyList<PlannerZoneProductReview.Application> Applications, IReadOnlyList<string> Added, IReadOnlyList<string> Removed)
{
    public sealed record Application(string Product, ApplicationPlanCalendarCellDto Cell);

    public static PlannerZoneProductReview? Create(ApplicationPlanCalendarDto calendar, Guid field,
        AssistantFertilizerProductRemovalDto? single, AssistantFertilizerZoneChangesDto? batch)
    {
        if (!calendar.IsEditable || calendar.FieldPubId != field || string.IsNullOrWhiteSpace(calendar.EditToken)
            || (single is null) == (batch is null))
            return null;
        var draft = batch ?? new AssistantFertilizerZoneChangesDto(single!.Year, single.PlanPubId, single.RevisionPubId,
            single.ZonePubId, calendar.EditToken, [new(single.ProductSnapshotPubId, single.ProductName, false)]);
        if (draft.CalendarEditToken != calendar.EditToken || draft.Year != calendar.Year
            || draft.PlanPubId != calendar.AnnualPlanPubId || draft.RevisionPubId != calendar.RevisionPubId
            || draft.ZonePubId != calendar.SelectedZonePubId || draft.Changes.Count is < 1 or > 20
            || draft.Changes.Select(change => change.ProductSnapshotPubId).Distinct().Count() != draft.Changes.Count
            || calendar.Zones.Where(item => item.PubId == draft.ZonePubId).Take(2).ToArray() is not [var zone])
            return null;
        var additions = draft.Changes.Where(change => change.Add).ToArray();
        var removals = draft.Changes.Where(change => !change.Add).ToArray();
        if (additions.Any(change => !calendar.AvailableProducts.Any(product => product.ProductSnapshotPubId == change.ProductSnapshotPubId
            && product.IsAvailable && SameName(product.ProductName, change.ProductName)))) return null;
        var rows = calendar.Rows.Where(row => row.ZoneProductPubId != Guid.Empty && removals.Any(change =>
            change.ProductSnapshotPubId == row.ProductSnapshotPubId && SameName(change.ProductName, row.ProductName))).ToArray();
        if (rows.Select(row => row.ProductSnapshotPubId).Distinct().Count() != removals.Length || rows.Length != removals.Length
            || rows.Sum(row => row.Cells.Count) + draft.Changes.Count > 1000) return null;
        var applications = rows.SelectMany(row => row.Cells.Select(cell => new Application(row.ProductName, cell)))
            .OrderBy(entry => entry.Cell.PlannedLocalDate).ToArray();
        var command = new SaveApplicationPlanGridDto(field, draft.Year, draft.PlanPubId, draft.RevisionPubId, draft.ZonePubId,
            calendar.EditToken, Guid.NewGuid(), [], applications.Select(entry => entry.Cell.PlanItemPubId).Order().ToArray(),
            AddedProductSnapshotPubIds: additions.Length == 0 ? null : additions.Select(change => change.ProductSnapshotPubId).Order().ToArray(),
            RemovedProductSnapshotPubId: single?.ProductSnapshotPubId, RemovedProductSnapshotPubIds: batch is null || removals.Length == 0
                ? null : removals.Select(change => change.ProductSnapshotPubId).Order().ToArray());
        return new(command, zone.ZoneName, applications, additions.Select(change => change.ProductName).ToArray(),
            removals.Select(change => change.ProductName).ToArray());
    }

    public bool MatchesPreview(ApplicationPlanGridResultDto result)
    {
        IReadOnlyList<Guid> removed = Command.RemovedProductSnapshotPubId is { } single ? [single] : Command.RemovedProductSnapshotPubIds ?? [];
        return result.PreviewOnly && MatchesReceipt(result, Command)
            && !result.Calendar.Rows.Any(row => removed.Contains(row.ProductSnapshotPubId))
            && (Command.AddedProductSnapshotPubIds ?? []).All(id => result.Calendar.Rows.Any(row => row.ProductSnapshotPubId == id
                && row.ZoneProductPubId != Guid.Empty));
    }

    public static bool MatchesReceipt(ApplicationPlanGridResultDto result, SaveApplicationPlanGridDto command)
        => result.OperationId == command.OperationId && result.Calendar.FieldPubId == command.FieldPubId
            && result.Calendar.Year == command.Year && result.Calendar.AnnualPlanPubId == command.AnnualPlanPubId
            && result.Calendar.RevisionPubId == command.RevisionPubId && result.Calendar.SelectedZonePubId == command.ZonePubId;

    static bool SameName(string first, string second) => PlanningProductNames.Key(first) == PlanningProductNames.Key(second);
}
