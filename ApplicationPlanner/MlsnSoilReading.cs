using Lib.Planning;

namespace AmsRecords.ApplicationPlanner;

public static class MlsnSoilReading
{
    // These catalogue identities are reserved for elemental soil analytes.
    // Old captures can contain an empty formula or a fertilizer oxide alias.
    private static readonly IReadOnlyDictionary<Guid, string> ElementalSoilAnalytes = new Dictionary<Guid, string>
    {
        [new("68bc36c1-9c14-f111-a7dc-ae969e0a02b5")] = "P",
        [new("efec5dd0-9c14-f111-a7dc-ae969e0a02b5")] = "K",
        [new("361de4fd-9c14-f111-a7dc-ae969e0a02b5")] = "Mg",
        [new("32e37805-9d14-f111-a7dc-ae969e0a02b5")] = "Ca",
        [new("f0ec5dd0-9c14-f111-a7dc-ae969e0a02b5")] = "S"
    };

    public static MlsnNutrientBudgetPolicy.ReportingBasis? GetBasis(PlanningSoilValueDto value)
    {
        var formula = value.ChemicalFormula?.Trim().Trim('(', ')').Trim();
        if (ElementalSoilAnalytes.TryGetValue(value.ChemicalPubId, out var element))
        {
            if (value.IsElemental == true && (string.IsNullOrEmpty(formula)
                || string.Equals(formula, element, StringComparison.OrdinalIgnoreCase)
                || FertilizerNutrientBasis.ElementalEquivalent(formula, 1m)?.Element == element))
                return new(element, 1m);
            return null;
        }
        return MlsnNutrientBudgetPolicy.GetReportingBasis(formula, value.IsElemental);
    }

    public static MlsnNutrientBudgetPolicy.ReportingBasis? GetExactBasis(PlanningSoilEvidenceDto test, PlanningSoilValueDto value)
        => value.Value is >= 0 and <= 1_000_000 && MlsnNutrientBudgetPolicy.IsMassConcentration(value.Unit)
            && test.Values.Count(candidate => candidate?.ChemicalPubId == value.ChemicalPubId) == 1
            && test.TextValues?.Any(text => text?.ChemicalPubId == value.ChemicalPubId) != true
            ? GetBasis(value) : null;
}
