using Lib.Enums;
using Lib.Lookups;
using Lib.Lookups.SoilTests;
using Lib.Utilities;
using static AmsRecords.SoilTests.SoilTestDtos;
using static AmsRecords.Units.UnitDtos;

namespace AmsRecords.SoilTests;

/// <summary>Entry units can be converted to a compatible stored unit without inventing catalogue IDs.</summary>
public sealed class SoilEntryUnits
{
    static readonly UnitTypes[] Families = [UnitTypes.SoilConcentration, UnitTypes.SoilEc, UnitTypes.SoilCec, UnitTypes.SoilPercent];
    readonly Dictionary<string, (AgronomyUnitDefinition Unit, UnitDto Base)> _displayOnly = new(StringComparer.Ordinal);
    readonly IReadOnlyList<UnitDto> _stored;

    public SoilEntryUnits(IReadOnlyList<UnitDto> stored)
    {
        _stored = stored;
        var choices = new List<Choice>();
        foreach (var unit in stored)
            choices.Add(new(unit.PubId.ToString(), unit.UnitShort, unit.UnitTypePubId, unit.ConversionFactor, unit.OffSet, false));

        foreach (var group in stored.Where(unit => unit.UnitTypePubId != Guid.Empty).GroupBy(unit => unit.UnitTypePubId))
        {
            var bases = group.Where(unit => unit.IsBase && unit.OffSet == 0m && unit.ConversionFactor > 0m).Take(2).ToArray();
            if (bases is not [var anchor]) continue;
            var family = Families.SingleOrDefault(type => UnitTypeMatcher.Matches(anchor.UnitTypeName, type));
            if (AgronomyUnitCatalog.FindLabUnit(anchor.UnitShort, family) is not { } baseDefinition) continue;
            var storedIds = group.Select(unit => AgronomyUnitCatalog.FindLabUnit(unit.UnitShort, family)?.Id).ToHashSet();
            foreach (var source in AgronomyUnitCatalog.All.Where(unit => unit.Type == family && !storedIds.Contains(unit.Id)))
            {
                var key = $"catalogue:{anchor.UnitTypePubId:D}:{source.Id}";
                choices.Add(new(key, source.DisplaySymbol, anchor.UnitTypePubId,
                    AgronomyUnitCatalog.Convert(1m, source.Id, baseDefinition.Id) * anchor.ConversionFactor, 0m, true));
                _displayOnly.Add(key, (source, anchor));
            }
        }
        Choices = choices;
    }

    public sealed record Choice(string UnitPubId, string UnitShort, Guid UnitTypePubId,
        decimal ConversionFactor, decimal OffSet, bool DisplayOnly);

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
        if (AgronomyUnitCatalog.FindLabUnit(destination.UnitShort, source.Unit.Type) is not { } target
            || !LabMeasurement.TryConvert(amount.Value, row.TextValue, source.Unit.Id, target.Id, out var value, out var text)
            || !SoilReadingPrecision.CanStore(value)) return false;
        prepared = row with { Value = value, TextValue = text, UnitPubId = destination.PubId };
        return true;
    }
}
