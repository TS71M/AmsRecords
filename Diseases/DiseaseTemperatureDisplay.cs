using Lib.Utilities;
using CatalogUnit = Lib.Enums.Units;

namespace AmsRecords.Diseases;

public static class DiseaseTemperatureDisplay
{
    public static AgronomyUnitDefinition Scale(CatalogUnit? unit)
        => AgronomyConverterCatalog.TemperatureScales.FirstOrDefault(option => option.Id == unit)
            ?? AgronomyUnitCatalog.Get(CatalogUnit.celsius);

    public static string Range(decimal minimumC, decimal maximumC, AgronomyUnitDefinition scale)
        => $"{Convert(minimumC, scale):0.##}–{Convert(maximumC, scale):0.##} {scale.DisplaySymbol}";

    public static string? NightMinimum(decimal minimumC, AgronomyUnitDefinition scale)
        => minimumC > 0m ? $"{Convert(minimumC, scale):0.##} {scale.DisplaySymbol}" : null;

    static decimal Convert(decimal celsius, AgronomyUnitDefinition scale)
        => AgronomyUnitCatalog.Convert(celsius, CatalogUnit.celsius, scale.Id);
}
