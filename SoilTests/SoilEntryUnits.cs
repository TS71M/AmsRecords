using Lib.Lookups;
using Lib.Lookups.SoilTests;
using Lib.Utilities;
using static AmsRecords.SoilTests.SoilTestDtos;
using static AmsRecords.Units.UnitDtos;

namespace AmsRecords.SoilTests;

/// <summary>Entry units can be converted to a compatible stored unit without inventing catalogue IDs.</summary>
public sealed class SoilEntryUnits
{
    readonly Dictionary<string, (AgronomyUnitDefinition Unit, UnitDto Base, decimal StoredFactor)> _displayOnly = new(StringComparer.Ordinal);
    readonly IReadOnlyList<UnitDto> _stored;

    public SoilEntryUnits(IReadOnlyList<UnitDto> stored)
    {
        _stored = stored;
        var choices = new List<Choice>();
        foreach (var unit in stored)
            choices.Add(new(unit.PubId.ToString(), unit.UnitShort, unit.UnitTypePubId, unit.ConversionFactor, unit.OffSet, false,
                unit.SoilCatalogueFactor));

        foreach (var group in stored.Where(unit => unit.UnitTypePubId != Guid.Empty).GroupBy(unit => unit.UnitTypePubId))
        {
            var bases = group.Where(unit => unit.IsBase && unit.OffSet == 0m && unit.ConversionFactor > 0m).Take(2).ToArray();
            if (bases is not [var anchor]) continue;
            if (anchor.StandardSoilScale is not { } baseDefinition) continue;
            var storedIds = group.Select(unit => LabResultDisplay.SoilSource(unit.UnitShort, baseDefinition.Type)?.Id).ToHashSet();
            foreach (var source in AgronomyUnitCatalog.All.Where(unit => unit.Type == baseDefinition.Type && !storedIds.Contains(unit.Id)))
            {
                var key = $"catalogue:{anchor.UnitTypePubId:D}:{source.Id}";
                var storedFactor = AgronomyUnitCatalog.Convert(1m, source.Id, baseDefinition.Id) * anchor.ConversionFactor;
                choices.Add(new(key, source.DisplaySymbol, anchor.UnitTypePubId, storedFactor, 0m, true, source.Factor));
                _displayOnly.Add(key, (source, anchor, storedFactor));
            }
        }
        Choices = choices;
    }

    public sealed record Choice(string UnitPubId, string UnitShort, Guid UnitTypePubId,
        decimal ConversionFactor, decimal OffSet, bool DisplayOnly, decimal? SoilCatalogueFactor = null);

    public IReadOnlyList<Choice> Choices { get; }

    public bool TryPrepare(SoilTestResultUpsertDto row, Guid? expectedType, string selected, out SoilTestResultUpsertDto prepared)
    {
        prepared = row;
        if (expectedType == Guid.Empty) expectedType = null;
        if (selected.Length == 0)
        {
            prepared = row with { UnitPubId = null };
            return !row.Value.HasValue || expectedType is null;
        }
        var stored = Guid.TryParse(selected, out var id)
            ? _stored.FirstOrDefault(unit => unit.UnitTypePubId == expectedType && unit.PubId == id) : null;
        if (stored is not null)
        {
            prepared = row with { UnitPubId = stored.PubId };
            return true;
        }
        if (!_displayOnly.TryGetValue(selected, out var source) || source.Base.UnitTypePubId != expectedType)
            return false;
        var amount = row.Value;
        if (amount is null)
        {
            if (string.IsNullOrWhiteSpace(row.TextValue)) return true;
            if (!LabMeasurement.TryParse(row.TextValue, out var bound, out _)) return false;
            amount = bound;
        }

        var destination = _stored.FirstOrDefault(unit => unit.PubId == row.UnitPubId && unit.UnitTypePubId == expectedType) ?? source.Base;
        var converted = destination.StandardSoilScale is { } target && target.Type == source.Unit.Type
            ? LabMeasurement.TryConvert(amount.Value, row.TextValue, source.Unit.Id, target.Id, out var value, out var text)
            : LabMeasurement.TryConvertLabScale(amount.Value, row.TextValue, source.StoredFactor, 0m,
                destination.ConversionFactor, destination.OffSet, out value, out text);
        if (!converted || value < 0m || !SoilReadingPrecision.CanStore(value)) return false;
        prepared = row with { Value = value, TextValue = text, UnitPubId = destination.PubId };
        return true;
    }
}
