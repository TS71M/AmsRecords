using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lib.Enums;
using Lib.Utilities;
using AgronomyUnit = Lib.Enums.Units;
using static AmsRecords.Irrigation.SprinklerPerformanceDtos;

namespace AmsRecords.Irrigation;

public static class DistributionMeasurementParser
{
    public const int MaximumCharacters = 64000;
    public const int MaximumPoints = 500;
    static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 8,
        Converters = { new MeasurementNumberConverter() }
    };

    /// <summary>Read retained evidence using the unit aliases in effect when it could be saved.</summary>
    public static DistributionImportPreview? Parse(string? json, out string? error)
        => Parse(json, requireExplicitFlow: false, out error);

    public static DistributionImportPreview? ParseImport(string? json, out string? error)
        => Parse(json, requireExplicitFlow: true, out error);

    static DistributionImportPreview? Parse(string? json, bool requireExplicitFlow, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(json) || json.Length > MaximumCharacters)
        { error = "Supply a measurement JSON document of at most 64,000 characters."; return null; }
        DistributionMeasurementImport? data;
        try { data = JsonSerializer.Deserialize<DistributionMeasurementImport>(json, Options); }
        catch (JsonException) { error = "Invalid measurement JSON or unsupported fields. Use the version 1 template; raw PRF/DTA/DTM files are not accepted."; return null; }
        if (data is null) { error = "Measurement data are required."; return null; }
        DistributionReportedQuantities? reported = null;
        if (data.Pressure is not null || data.Height is not null || data.Flow is not null)
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = Options.MaxDepth });
            if (document.RootElement.EnumerateObject().Any(property =>
                (data.Pressure is not null && property.Name.Equals("pressureBar", StringComparison.OrdinalIgnoreCase)) ||
                (data.Height is not null && property.Name.Equals("heightM", StringComparison.OrdinalIgnoreCase)) ||
                (data.Flow is not null && property.Name.Equals("flowM3H", StringComparison.OrdinalIgnoreCase))))
            { error = "Specify each test quantity once, using its metric field or a value and unit."; return null; }

            if (requireExplicitFlow && AgronomyUnitCatalog.IsUnqualifiedGallonFlow(data.Flow?.Unit))
            { error = "Specify whether the reported flow uses US or Imperial gallons."; return null; }

            if (!TryReadQuantity(data.Pressure, data.PressureBar, UnitTypes.AirPressure, AgronomyUnit.bar, out var pressure) ||
                !TryReadQuantity(data.Height, data.HeightM, UnitTypes.Length, AgronomyUnit.m, out var height) ||
                !TryReadQuantity(data.Flow, data.FlowM3H, UnitTypes.Flow, AgronomyUnit.flow_m3h, out var flow))
            { error = "Specify a numeric value and a supported unit for each test quantity."; return null; }

            if (data.Pressure is not null)
            {
                if (pressure is < 0.001m or > 100m)
                { error = "Pressure must be between 0.001 and 100 bar after conversion."; return null; }
                // Pressure is a catalogue key with three decimal places in bar.
                pressure = decimal.Round(pressure, 3, MidpointRounding.AwayFromZero);
            }
            reported = new(data.Pressure, data.Flow, data.Height);
            data = data with { PressureBar = pressure, HeightM = height, FlowM3H = flow, Pressure = null, Height = null, Flow = null };
        }
        error = Validate(data);
        if (error is not null) return null;
        var distance = AgronomyUnitCatalog.Find(data.DistanceUnit, UnitTypes.Length);
        var rate = AgronomyUnitCatalog.Find(data.ApplicationUnit, UnitTypes.RainRate);
        if (distance is null || rate is null)
        {
            error = "Use a supported distance and application rate unit. Convert catch depth to a rate using the actual test duration first.";
            return null;
        }
        var radius = UnitScale.ToBase(data.Points[^1].Distance, distance.Factor, distance.Offset);
        if (radius is < 0.001m or > 200m)
        { error = "Measured radius must be between 0.001 and 200 metres."; return null; }
        var maximum = data.Points.Max(p => p.Application);
        var points = data.Points.Select(p => new SprinklerDistributionPointSaveDto(
            decimal.Round(UnitScale.ToBase(p.Distance, distance.Factor, distance.Offset) / radius, 6, MidpointRounding.AwayFromZero),
            decimal.Round(p.Application / maximum, 6, MidpointRounding.AwayFromZero))).ToList();
        if (points.Select(p => p.NormalizedDistance).Distinct().Count() != points.Count)
        { error = "Distances collide at the catalogue's six-decimal precision."; return null; }
        var integratedFlow = IntegrateFlow(data, distance, rate);
        var recovery = integratedFlow / (double)data.FlowM3H * 100;
        var volumeCheck = FormattableString.Invariant($" Piecewise-linear integration of the absolute radial samples gives {integratedFlow:F4} m³/h, or {recovery:F1}% of the stated measured flow. Review units, test duration, collection losses and sampling before activation. This diagnostic does not certify the test or rescale its measurements.");
        return new(data, radius, points,
            "Imported tests are saved inactive. These are measurements for the stated nozzle option and test conditions, not manufacturer set approval. Activate only after verifying applicability and matching pressure-performance data. No interpolation or extrapolation of measured profiles is performed." + volumeCheck,
            integratedFlow, recovery) { ReportedQuantities = reported };
    }

    static bool TryReadQuantity(DistributionMeasurementQuantity? quantity, decimal metricValue, UnitTypes type, AgronomyUnit target, out decimal value)
    {
        value = metricValue;
        if (quantity is null) return true;
        var source = AgronomyUnitCatalog.Find(quantity.Unit, type);
        if (source is null || quantity.Value is not { } amount ||
            !AgronomyUnitCatalog.TryConvert(amount, source.Id, target, out var converted)) return false;
        value = converted.GetValueOrDefault();
        return true;
    }

    sealed class MeasurementNumberConverter : JsonConverter<decimal>
    {
        public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetDecimal(out var number)) return number;
            if (reader.TokenType == JsonTokenType.String)
            {
                var text = reader.GetString();
                if (decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number) ||
                    AgronomyQuantityNumber.TryParseFraction(text, out number)) return number;
            }
            throw new JsonException("Expected a decimal number or fraction.");
        }

        public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options)
            => writer.WriteNumberValue(value);
    }

    static double IntegrateFlow(DistributionMeasurementImport data, AgronomyUnitDefinition distance, AgronomyUnitDefinition rate)
    {
        decimal radialIntegral = 0;
        for (var i = 1; i < data.Points.Count; i++)
        {
            var a = data.Points[i - 1]; var b = data.Points[i];
            var r0 = UnitScale.ToBase(a.Distance, distance.Factor, distance.Offset);
            var r1 = UnitScale.ToBase(b.Distance, distance.Factor, distance.Offset);
            var p0 = UnitScale.ToBase(a.Application, rate.Factor, rate.Offset);
            var p1 = UnitScale.ToBase(b.Application, rate.Factor, rate.Offset);
            // Exact integral of r*p(r) for a linear segment. Integrating depth alone
            // would miss the increasing area of successive radial rings.
            radialIntegral += (r1 - r0) / 6 * ((2 * r0 + r1) * p0 + (r0 + 2 * r1) * p1);
        }
        // Current import contract is full-circle; mm/h times m² gives litres per hour.
        return 2 * Math.PI * (double)AgronomyUnitCatalog.Convert(radialIntegral, AgronomyUnit.flow_lh, AgronomyUnit.flow_m3h);
    }

    static string? Validate(DistributionMeasurementImport d)
    {
        if (d.SchemaVersion != 1) return "Only measurement schema version 1 is supported.";
        if (d.Pattern != "Radial" || d.ApplicationScope != "NozzleOption" || d.ArcDegrees != 360)
            return "This importer accepts full-circle radial tests of the exact nozzle option only. Whole-assembly, partial-circle and 2D tests require a context-aware format; they must not be flattened or borrowed.";
        if (!Text(d.Manufacturer, 120) || !Text(d.ModelCode, 80) || !Text(d.NozzleCode, 80) ||
            !Text(d.Position, 40) || !Text(d.Generation, 120))
            return "Manufacturer, model code, nozzle code, position and generation are required within the template limits.";
        if (!Text(d.Source, 500) || !Text(d.TestId, 120) || !Text(d.ReusePermission, 1000) || !Text(d.TestConditions, 2000))
            return "Supply the source (500 characters), test ID (120), reuse permission evidence (1,000), and test conditions (2,000).";
        if (d.SourceSha256 is null || d.SourceSha256.Length != 64 || d.SourceSha256.Any(c => !Uri.IsHexDigit(c)))
            return "Supply the SHA-256 fingerprint of the original source file (64 hexadecimal characters).";
        if (d.TestDate == default || d.TestDate > DateOnly.FromDateTime(DateTime.UtcNow)) return "Supply a valid test date that is not in the future.";
        if (d.PressureBar is < 0.001m or > 100m || decimal.Round(d.PressureBar, 3) != d.PressureBar)
            return "Pressure must be 0.001–100 bar with at most three decimal places.";
        if (d.HeightM is < 0m or > 20m || d.FlowM3H is <= 0m or > 1000m) return "Supply test height (0–20 m) and measured flow (greater than zero, at most 1,000 m³/h).";
        if (d.Points is null || d.Points.Count is < 3 or > MaximumPoints || d.Points.Any(p => p is null))
            return "Supply 3–500 measured points, including the origin and the end of the pattern.";
        if (d.Points.Any(p => p.Distance is < 0 or > 1000 || p.Application is < 0 or >= 9999))
            return "Measurements must be nonnegative and within limits. Missing-value sentinels such as 9999 must be resolved against the original source.";
        if (d.Points[0].Distance != 0 || d.Points[^1].Application != 0 || d.Points.Max(p => p.Application) <= 0)
            return "A complete measured profile must start at distance zero, include positive application, and end at measured zero application. Do not invent endpoints.";
        if (d.Points.Zip(d.Points.Skip(1)).Any(p => p.First.Distance >= p.Second.Distance))
            return "Measurement distances must be unique and strictly increasing.";
        return null;
    }

    static bool Text(string? value, int maximum) => !string.IsNullOrWhiteSpace(value) && value.Length <= maximum &&
        !value.StartsWith("REPLACE:", StringComparison.OrdinalIgnoreCase);
}
