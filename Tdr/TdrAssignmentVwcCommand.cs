using System.Globalization;
using System.Text.RegularExpressions;
using Lib.Utilities;
using CatalogUnit = Lib.Enums.Units;

namespace AmsRecords.Tdr;

public static class TdrAssignmentVwcCommand
{
    public const string Assignment = @"^\s*(?:(?:please|bitte)\s+)?(?:assign|reassign|ordne|weise)\b.*\b(?:tdr|vwc)\b";
    public const string Reading = @"(?<![\p{L}\d.,+\-])(?<vwc>[+-]?[0-9]{1,3}(?:[.,][0-9]{1,6})?)\s*(?:(?<fraction>m(?:³|\^?3)\s*/\s*m(?:³|\^?3))(?![\p{L}\d])|%|percent\b|per cent\b|prozent\b)";
    const RegexOptions Words = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    public static string? Display(decimal? vwc) => vwc?.ToString("0.0", CultureInfo.InvariantCulture);
    public static decimal FractionFactor => AgronomyUnitCatalog.Convert(1m, CatalogUnit.soil_fraction, TdrVwcUnits.Canonical);

    public static bool MatchesReportedValue(string question, decimal? savedVwc)
    {
        if (!Regex.IsMatch(question, Assignment, Words)) return true;
        var readings = Regex.Matches(question, Reading, Words);
        return readings.Count == 0 || readings.Count == 1 && Display(savedVwc) is { } shown
            && decimal.TryParse(readings[0].Groups["vwc"].Value.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out var reported)
            && decimal.TryParse(shown, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var displayed)
            && AgronomyUnitCatalog.Convert(reported, readings[0].Groups["fraction"].Success ? CatalogUnit.soil_fraction : TdrVwcUnits.Canonical,
                TdrVwcUnits.Canonical) == displayed;
    }
}
