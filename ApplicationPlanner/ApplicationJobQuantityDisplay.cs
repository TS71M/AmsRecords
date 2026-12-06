using System.Globalization;
using Lib.Enums;
using Lib.Planning;
using Lib.Utilities;
using CatalogUnit = Lib.Enums.Units;

namespace AmsRecords.ApplicationPlanner;

/// <summary>Re-expresses stored preparation and execution quantities for display.</summary>
public sealed class ApplicationJobQuantityDisplay
{
    public static IReadOnlyList<AgronomyUnitDefinition> MassOptions { get; } =
        AgronomyUnitCatalog.All.Where(unit => unit.Type == UnitTypes.Mass).ToArray();
    public static IReadOnlyList<AgronomyUnitDefinition> VolumeOptions { get; } =
        AgronomyUnitCatalog.All.Where(unit => unit.Type == UnitTypes.Volume).ToArray();
    public static IReadOnlyList<AgronomyUnitDefinition> AreaOptions { get; } =
        AgronomyUnitCatalog.All.Where(unit => unit.Type == UnitTypes.Surface).ToArray();

    public CatalogUnit MassUnit { get; }
    public CatalogUnit VolumeUnit { get; }
    public CatalogUnit CarrierVolumeUnit { get; }
    public CatalogUnit AreaUnit { get; }
    public CatalogUnit NutrientMassUnit { get; }
    public FertilizerRateDefinition? MassRate { get; }
    public FertilizerRateDefinition? VolumeRate { get; }

    public ApplicationJobQuantityDisplay(CatalogUnit? mass = null, CatalogUnit? volume = null, CatalogUnit? area = null,
        CatalogUnit? nutrientMass = null, FertilizerApplicationRateUnit? massRate = null, FertilizerApplicationRateUnit? volumeRate = null,
        CatalogUnit? carrierVolume = null)
    {
        MassUnit = MassOptions.FirstOrDefault(unit => unit.Id == mass)?.Id ?? CatalogUnit.kg;
        VolumeUnit = VolumeOptions.FirstOrDefault(unit => unit.Id == volume)?.Id ?? CatalogUnit.l;
        CarrierVolumeUnit = VolumeOptions.FirstOrDefault(unit => unit.Id == carrierVolume)?.Id ?? VolumeUnit;
        AreaUnit = AreaOptions.FirstOrDefault(unit => unit.Id == area)?.Id ?? CatalogUnit.m2;
        NutrientMassUnit = MassOptions.FirstOrDefault(unit => unit.Id == nutrientMass)?.Id ?? CatalogUnit.g;
        MassRate = CompatibleRate(massRate, FertilizerProductQuantityUnit.Kilograms);
        VolumeRate = CompatibleRate(volumeRate, FertilizerProductQuantityUnit.Litres);
    }

    static FertilizerRateDefinition? CompatibleRate(FertilizerApplicationRateUnit? unit, FertilizerProductQuantityUnit family)
        => FertilizerRateDefinitions.Find(unit) is { } rate && rate.QuantityUnit == family ? rate : null;

    public static IReadOnlySet<FertilizerProductQuantityUnit> AvailableRateFamilies(ApplicationPreparedPassDto job)
        => AvailableRateFamilies((job.InstructionHistory ?? []).Select(revision => revision.Recipe).Prepend(job.Recipe)
            .SelectMany(recipe => recipe.Products));

    public static IReadOnlySet<FertilizerProductQuantityUnit> AvailableRateFamilies(IEnumerable<ApplicationPreparedPassProductDto> products)
        => products.Select(product => FertilizerRateDefinitions.FindRecorded(product.RateUnit)?.QuantityUnit)
            .OfType<FertilizerProductQuantityUnit>().ToHashSet();

    public static (bool Mass, bool Volume, bool CarrierVolume) AvailableDimensions(ApplicationPreparedPassDto job)
    {
        var recipes = (job.InstructionHistory ?? []).Select(revision => revision.Recipe).Prepend(job.Recipe).ToArray();
        var reports = job.Events.Where(report => report.EventType == ApplicationPreparedPassEventType.CloseoutRecorded).ToArray();
        var units = recipes.SelectMany(recipe => recipe.Products.Select(product => product.QuantityUnit)
                .Concat((recipe.Loads ?? []).SelectMany(load => load.Products.Select(product => product.Unit)))
                .Concat(recipe.Steps.Where(step => step.Kind == "AddProduct" && step.Amount.HasValue).Select(step => step.Unit)))
            .Concat(reports.SelectMany(report => report.ActualProducts.Select(product => product.Unit)));
        var dimensions = units.Select(ProductUnitType).ToHashSet();
        var hasWater = recipes.Any(recipe => recipe.TotalCarrierVolumeLitres > 0
                || recipe.Loads?.Any(load => load.WaterLitres > 0) == true
                || recipe.Steps.Any(step => step.Kind is "InitialWater" or "TopUp" && step.Amount > 0))
            || reports.Any(report => report.ActualCarrierVolumeLitres.HasValue);
        return (dimensions.Contains(UnitTypes.Mass), dimensions.Contains(UnitTypes.Volume), hasWater);
    }

    public static UnitTypes? ProductUnitType(string? unit) => FindProductUnit(unit)?.Type;

    public string Water(decimal? litres)
        => Quantity(litres, AgronomyUnitCatalog.Get(CatalogUnit.l), CarrierVolumeUnit, "L");

    public string NutrientMass(decimal grams)
        => NutrientMass(grams, CatalogUnit.g);

    public string NutrientMass(decimal amount, CatalogUnit sourceUnit)
    {
        var source = AgronomyUnitCatalog.Get(sourceUnit);
        return Quantity(amount, source, NutrientMassUnit, source.DisplaySymbol);
    }

    public string Area(decimal? squareMetres)
        => Quantity(squareMetres, AgronomyUnitCatalog.Get(CatalogUnit.m2), AreaUnit, "m²");

    public string CarrierRate(decimal litresPerHectare)
    {
        return FormatQuantity(ApplicationCarrierRate.ConvertFromLitresPerHectare(litresPerHectare, CarrierVolumeUnit, AreaUnit),
            $"{AgronomyUnitCatalog.Get(CarrierVolumeUnit).DisplaySymbol}/{AgronomyUnitCatalog.Get(AreaUnit).DisplaySymbol}");
    }

    public string Product(decimal? amount, string? unit)
        => Product(amount, unit, convertMass: true, convertVolume: true);

    public string Product(decimal? amount, string? unit, bool convertMass, bool convertVolume)
    {
        if (amount is not decimal original) return "—";
        var product = ProductMeasurement(original, unit, convertMass, convertVolume);
        return FormatQuantity(product.Amount, ApplicationUnitLabels.Format(product.Unit));
    }

    public string ProductRate(decimal amount, string? unit)
    {
        var source = FertilizerRateDefinitions.FindRecorded(unit);
        var target = source?.QuantityUnit switch
        {
            FertilizerProductQuantityUnit.Kilograms => MassRate,
            FertilizerProductQuantityUnit.Litres => VolumeRate,
            _ => null
        };
        if (source is not null && target is not null && source.Unit != target.Unit)
        {
            try { return FormatQuantity(FertilizerRateDefinitions.Convert(amount, source, target), target.Label); }
            catch (OverflowException) { return FormatQuantity(amount, source.Label); }
        }
        return FormatQuantity(amount, source?.Label ?? ApplicationUnitLabels.Format(unit));
    }

    public (decimal Amount, string? Unit) ProductMeasurement(decimal amount, string? unit,
        bool convertMass = true, bool convertVolume = true)
    {
        var source = FindProductUnit(unit);
        return source?.Type switch
        {
            UnitTypes.Mass when convertMass => Reexpress(amount, source, MassUnit, unit),
            UnitTypes.Volume when convertVolume => Reexpress(amount, source, VolumeUnit, unit),
            _ => (amount, unit)
        };
    }

    public string Step(ApplicationPreparedPassStepDto step)
        => step.Kind switch
        {
            "InitialWater" or "TopUp" => Quantity(step.Amount, AgronomyUnitCatalog.Find(step.Unit, UnitTypes.Volume), CarrierVolumeUnit, step.Unit),
            "Apply" => Quantity(step.Amount, AgronomyUnitCatalog.Find(step.Unit, UnitTypes.Surface), AreaUnit, step.Unit),
            "AddProduct" => Product(step.Amount, step.Unit),
            _ => Quantity(step.Amount, null, default, ApplicationUnitLabels.Format(step.Unit))
        };

    public static AgronomyUnitDefinition? FindProductUnit(string? unit)
        => unit?.Trim().ToLowerInvariant() switch
        {
            "litres" => AgronomyUnitCatalog.Get(CatalogUnit.l),
            "kilograms" => AgronomyUnitCatalog.Get(CatalogUnit.kg),
            _ => AgronomyUnitCatalog.Find(unit, UnitTypes.Mass) ?? AgronomyUnitCatalog.Find(unit, UnitTypes.Volume)
        };

    static string Quantity(decimal? amount, AgronomyUnitDefinition? source, CatalogUnit target, string label)
    {
        if (amount is not decimal original) return "—";
        var (value, unit) = Reexpress(original, source, target, label);
        return FormatQuantity(value, unit ?? "");
    }

    static (decimal Amount, string? Unit) Reexpress(decimal original, AgronomyUnitDefinition? source, CatalogUnit target, string? label)
    {
        if (source is not null && AgronomyUnitCatalog.TryConvert(original, source.Id, target, out var converted)
            && converted is decimal convertedValue)
            return (convertedValue, AgronomyUnitCatalog.Get(target).DisplaySymbol);
        return (original, label);
    }

    static string FormatQuantity(decimal value, string label)
    {
        var format = value != 0 && Math.Abs(value) < .0000005m ? "0.###E+0" : "0.######";
        return $"{value.ToString(format, CultureInfo.CurrentCulture)} {label}".TrimEnd();
    }
}
