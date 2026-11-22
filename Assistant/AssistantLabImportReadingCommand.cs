using System.Text.RegularExpressions;
using Lib.Lookups;
using Lib.Lookups.WaterTests;

namespace AmsRecords.Assistant;

public sealed record AssistantLabImportReadingCommand(string Analyte, string Reading)
{
    const RegexOptions Words = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Instruction = new(
        @"\A(?:(?:please|bitte)\s+)?(?:(?:set|correct|change)\s+(?:the\s+)?(?<analyte>[^\r\n]+?)\s+to|(?:setze|korrigiere|ändere)\s+(?:den\s+|das\s+)?(?<analyte>[^\r\n]+?)\s+auf)\s+(?<reading>[^\r\n]+)\z", Words);
    static readonly Regex Quantity = new(
        @"\A(?:(?<exact>exactly|genau)\s+|(?<word>less than or equal to|greater than or equal to|less than|greater than|approximately|kleiner oder gleich|größer oder gleich|kleiner als|größer als|ungefähr)\s+|(?<symbol><=|>=|[<>≤≥~≈])\s*)?(?<number>[+-]?(?:[0-9]+(?:[.,'’\u00a0\u202f][0-9]+)*|[.,][0-9]+)(?:[eE][+-]?[0-9]+)?)(?:\s*(?<unit>[\p{L}µμ°]+(?:\s*/\s*[\p{L}]+)?))?(?:\s+(?:as|als)\s+(?<basis>[\p{L}\p{N}₂₃₄₅-]+))?\z", Words);

    public static AssistantLabImportReadingCommand? Read(string question)
    {
        if (question.Length > 250 || question.Contains('?') || Instruction.Match(question.Trim()) is not { Success: true } match)
            return null;
        return new(match.Groups["analyte"].Value, match.Groups["reading"].Value.TrimEnd('.', '!').TrimEnd());
    }

    public (string Analyte, string Sample)? SoilTarget()
    {
        var target = Regex.Match(Analyte, @"\A(?<analyte>.+?)\s+(?:in|im)\s+(?<sample>.+)\z", Words);
        if (!target.Success) return null;
        static string Label(Group group) => group.Value.Trim().Trim('"', '“', '”', '„').Trim();
        var analyte = Label(target.Groups["analyte"]);
        var sample = Label(target.Groups["sample"]);
        return analyte.Length != 0 && sample.Length != 0 ? (analyte, sample) : null;
    }

    public static bool SameTarget(string? left, string? right)
        => !string.IsNullOrWhiteSpace(left) && string.Equals(left.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);

    public bool Matches(string code)
    {
        if (WaterTestCatalog.Find(code) is not { IsNumeric: true } definition) return false;
        var name = Analyte.Trim();
        if (string.Equals(name, code, StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, definition.DisplayName, StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, definition.DisplayName.Split('(', 2)[0].Trim(), StringComparison.OrdinalIgnoreCase)) return true;
        return (name.ToLowerInvariant(), code) switch {
            ("ph", "ph_lab") or ("nitrate", "nitrate_no3") or ("chloride", "chloride_cl")
                or ("sulfate" or "sulphate", "sulfate_so4") or ("sodium", "sodium_na2o")
                or ("conductivity" or "leitfähigkeit", "conductivity_25c") => true,
            _ => false
        };
    }

    public bool TryReadValue(string code, string currentQualifier, out decimal value, out string? qualified)
    {
        var expectedUnit = WaterTestCatalog.Find(code)?.UnitLabel;
        var expectedBasis = WaterTestCatalog.RequiredBasis(code);
        return TryReadReading(currentQualifier, (unit, basis) => Matches(code)
            && (unit is null || expectedUnit is not null) && (basis is null || expectedBasis is not null)
            && !WaterTestCatalog.NeedsMappingReview(code, unit ?? expectedUnit,
                basis?.Normalize(System.Text.NormalizationForm.FormKC) ?? expectedBasis), out value, out qualified);
    }

    public bool TryReadSoilValue(string? expectedUnit, string currentQualifier, out decimal value, out string? qualified)
        => TryReadReading(currentQualifier, (unit, basis) => basis is null && (unit is null || SameTarget(unit, expectedUnit)),
            out value, out qualified);

    bool TryReadReading(string currentQualifier, Func<string?, string?, bool> acceptsUnitAndBasis, out decimal value, out string? qualified)
    {
        value = 0;
        qualified = null;
        if (Quantity.Match(Reading) is not { Success: true } match) return false;
        var unit = match.Groups["unit"];
        var basis = match.Groups["basis"];
        if (!acceptsUnitAndBasis(unit.Success ? unit.Value : null, basis.Success ? basis.Value : null)) return false;
        var qualifier = match.Groups["word"].Value.ToLowerInvariant() switch {
            "less than or equal to" or "kleiner oder gleich" => "<=",
            "greater than or equal to" or "größer oder gleich" => ">=",
            "less than" or "kleiner als" => "<",
            "greater than" or "größer als" => ">",
            "approximately" or "ungefähr" => "~",
            _ => match.Groups["symbol"].Value
        };
        if (qualifier.Length == 0 && !string.IsNullOrWhiteSpace(currentQualifier) && !match.Groups["exact"].Success)
            return false;
        return LabMeasurement.TryParse(qualifier + match.Groups["number"].Value, out value, out qualified) && value >= 0;
    }
}
