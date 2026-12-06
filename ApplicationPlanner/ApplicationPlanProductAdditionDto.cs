namespace AmsRecords.ApplicationPlanner;

public sealed record ApplicationPlanProductCandidateDto(Guid PubId, string Name, string Category, string InventoryUnit,
    Guid? OwnerIbuPubId = null, string OwnerName = "")
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public decimal? PackSize { get; init; }

    public string PackLabel()
    {
        var unit = AmsRecords.Procural.ProcurementReceivingPolicy.DisplayQuantityUnit(InventoryUnit);
        return PackSize is > 0 ? $"{PackSize:0.######} {unit}" : unit ?? "";
    }
}
public sealed record ApplicationPlanProductCandidatesDto(int Page, bool HasMore, IReadOnlyList<ApplicationPlanProductCandidateDto> Rows);
public sealed record AddApplicationPlanProductDto(Guid PlanPubId, Guid RevisionPubId, Guid SourceProductPubId,
    decimal? InventoryQuantity, bool PreviewOnly = true, string? ExpectedToken = null)
{
    public const int InventoryPrecision = 3;
}
public sealed record ApplicationPlanProductAdditionDto(string ExpectedToken, bool PreviewOnly,
    ApplicationPlannerDtos.UpdateApplicationPlanProductSnapshotDto Product);
