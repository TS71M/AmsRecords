using Lib.Enums;
using Lib.Utilities;
using CatalogUnit = Lib.Enums.Units;

namespace AmsRecords.Tdr;

public static class TdrSensorDisplayUnits
{
    public const CatalogUnit CanonicalTemperature = CatalogUnit.celsius;
    public const CatalogUnit CanonicalConductivity = CatalogUnit.ec_mscm;
    public const CatalogUnit CanonicalDistance = CatalogUnit.km;

    public static IReadOnlyList<AgronomyUnitDefinition> Temperatures { get; } =
        AgronomyConverterCatalog.TemperatureScales;
    public static IReadOnlyList<AgronomyUnitDefinition> Conductivities { get; } =
        Array.AsReadOnly(AgronomyUnitCatalog.All.Where(unit => unit.Type == UnitTypes.SoilEc).ToArray());
    public static IReadOnlyList<AgronomyUnitDefinition> Distances { get; } =
        Array.AsReadOnly(AgronomyUnitCatalog.All.Where(unit => unit.Type == UnitTypes.Length).ToArray());

    public static CatalogUnit TemperatureUnit(CatalogUnit? unit)
        => Temperatures.FirstOrDefault(option => option.Id == unit)?.Id ?? CanonicalTemperature;

    public static CatalogUnit ConductivityUnit(CatalogUnit? unit)
        => Conductivities.FirstOrDefault(option => option.Id == unit)?.Id ?? CanonicalConductivity;

    public static CatalogUnit DistanceUnit(CatalogUnit? unit)
        => Distances.FirstOrDefault(option => option.Id == unit)?.Id ?? CanonicalDistance;

    public static string? Distance(decimal? kilometres, CatalogUnit? unit)
    {
        if (kilometres is not >= 0m) return null;
        var display = DistanceUnit(unit);
        var format = display == CatalogUnit.km ? "0.0" : display == CatalogUnit.mile ? "0.00" : "0";
        return Format(kilometres, CanonicalDistance, display, format);
    }

    public static string Temperature(decimal? celsius, CatalogUnit? unit)
        => Format(celsius, CanonicalTemperature, TemperatureUnit(unit), "0.0");

    public static string Conductivity(decimal? millisiemensPerCentimetre, CatalogUnit? unit)
    {
        var display = ConductivityUnit(unit);
        // Keep the same representable increment as 0.001 mS/cm across display scales.
        var format = display switch
        {
            CatalogUnit.ec_sm => "0.0000",
            CatalogUnit.ec_msm => "0.0",
            CatalogUnit.ec_uscm => "0",
            _ => "0.000"
        };
        return Format(millisiemensPerCentimetre, CanonicalConductivity, display, format);
    }

    static string Format(decimal? value, CatalogUnit source, CatalogUnit target, string format)
        => value is decimal reading
            ? $"{AgronomyUnitCatalog.Convert(reading, source, target).ToString(format)} {AgronomyUnitCatalog.Get(target).DisplaySymbol}"
            : "—";
}
