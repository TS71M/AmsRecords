using System.Text.RegularExpressions;
using Lib.Lookups;
using Lib.Lookups.WaterTests;
using Lib.Utilities;
using WaterUnit = Lib.Enums.Units;

namespace AmsRecords.Assistant;

public sealed record AssistantLabImportReadingCommand(string Analyte, string Reading)
{
    const RegexOptions Words = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    public const string InstructionPattern =
        @"(?:(?:please|bitte)\s+)?(?:(?:set|correct|change)\s+(?:the\s+)?(?<english>[^\r\n]+?)\s+to|(?:setze|korrigiere|ändere)\s+(?:den\s+|das\s+|die\s+)?(?<german>[^\r\n]+?)\s+auf)\s+(?<reading>[^\r\n]+)";
    static readonly Regex Instruction = new(@"\A" + InstructionPattern + @"\z", Words);
    static readonly Regex Quantity = new(
        @"\A(?:(?<exact>exactly|genau)\s+|(?<word>less than or equal to|greater than or equal to|kleiner oder gleich|größer oder gleich|at most|at least|höchstens|mindestens|less than|greater than|kleiner als|größer als|below|above|unter|über|approximately|ungefähr)\s+|(?<symbol><=|>=|[<>≤≥~≈])\s*)?(?<number>[+-]?(?:[0-9]+(?:[.,'’\u00a0\u202f][0-9]+)*|[.,][0-9]+)(?:[eE][+-]?[0-9]+)?)(?:\s*(?!(?:as|als)\s)(?<unit>[\p{L}µμ°%][^\r\n]*?))?(?:\s+(?:as|als)\s+(?<basis>[\p{L}\p{N}+⁺-]+(?:[ \t]+[\p{L}]+)*))?\z", Words);

    public sealed record ParsedReading(decimal Value, string? Qualified, string? Unit, string? Basis);

    public static string SoilBasis(string label)
        => Regex.Match(label, @"\((?:(?:as|als|in)\s+)?(?<formula>[A-Z][A-Za-z0-9₂₃₄₅]{0,12})\)").Groups["formula"].Value;

    public static IEnumerable<string> SoilAnalyteNames(string label)
    {
        var name = label.Split('(', 2)[0].Trim();
        var basis = SoilBasis(label);
        return basis.Length == 0 ? [label.Trim(), name] : [label.Trim(), name, basis, $"{name} as {basis}", $"{name} als {basis}"];
    }

    public static AssistantLabImportReadingCommand? Read(string question)
    {
        if (question.Length > 250 || question.Contains('?') || Instruction.Match(question.Trim()) is not { Success: true } match)
            return null;
        var name = match.Groups["english"].Success ? match.Groups["english"].Value : match.Groups["german"].Value;
        return new(name, match.Groups["reading"].Value.TrimEnd('.', '!').TrimEnd());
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

    public static IReadOnlyList<string> WaterTargetNames { get; } = WaterTestCatalog.All.Where(row => row.IsNumeric)
        .SelectMany(Names).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public bool Matches(string code) => WaterTestCatalog.Find(code) is { IsNumeric: true } definition
        && Names(definition).Contains(Analyte.Trim(), StringComparer.OrdinalIgnoreCase);

    static IEnumerable<string> Names(WaterTestCatalog.WaterTestRowDefinition definition)
    {
        string[] common = definition.ResultCode switch {
            "ph_lab" => ["ph"],
            "nitrate_no3" => ["nitrate"],
            "chloride_cl" => ["chloride"],
            "sulfate_so4" => ["sulfate", "sulphate"],
            "sodium_na2o" => ["sodium"],
            "conductivity_25c" => ["conductivity", "leitfähigkeit"],
            _ => []
        };
        return [definition.ResultCode, definition.DisplayName, definition.DisplayName.Split('(', 2)[0].Trim(),
            .. WaterTestCatalog.LabAliases(definition.ResultCode), .. common];
    }

    public bool TryReadValue(string code, string currentQualifier, out decimal value, out string? qualified, WaterUnit? displayUnit = null)
    {
        value = 0;
        qualified = null;
        if (WaterTestCatalog.Find(code) is not { } definition || !Matches(definition.ResultCode)
            || ReadReading(currentQualifier) is not { } reading) return false;
        if (WaterTestCatalog.TargetUnit(definition) is { } target)
        {
            var selected = displayUnit ?? target;
            if (!AgronomyUnitCatalog.TryConvert(null, selected, target, out _)) return false;
            var unit = reading.Unit ?? (selected == target ? definition.UnitLabel : AgronomyUnitCatalog.Get(selected).Symbol);
            var basis = reading.Basis?.Normalize(System.Text.NormalizationForm.FormKC) ?? WaterTestCatalog.RequiredBasis(definition.ResultCode);
            if (WaterTestCatalog.NeedsMappingReview(definition.ResultCode, unit, basis))
                return WaterTestCatalog.TryConvertReportedReading(definition.ResultCode, unit, basis,
                    reading.Value, reading.Qualified, out value, out qualified);
            if (!WaterTestCatalog.TryPrepareReading(reading.Value, reading.Qualified, target, target, out _, out _)) return false;
        }
        else if (displayUnit is not null || reading.Unit is not null || reading.Basis is not null) return false;
        (value, qualified) = (reading.Value, reading.Qualified);
        return true;
    }

    public bool TryReadSoilValue(string? expectedUnit, string currentQualifier, out decimal value, out string? qualified)
    {
        value = 0;
        qualified = null;
        if (ReadReading(currentQualifier) is not { Basis: null } reading
            || reading.Unit is not null && !SameTarget(reading.Unit, expectedUnit)) return false;
        (value, qualified) = (reading.Value, reading.Qualified);
        return true;
    }

    public ParsedReading? ReadReading(string currentQualifier)
    {
        if (Quantity.Match(Reading) is not { Success: true } match) return null;
        var qualifier = match.Groups["word"].Value.ToLowerInvariant() switch {
            "less than or equal to" or "kleiner oder gleich" or "at most" or "höchstens" => "<=",
            "greater than or equal to" or "größer oder gleich" or "at least" or "mindestens" => ">=",
            "less than" or "kleiner als" or "below" or "unter" => "<",
            "greater than" or "größer als" or "above" or "über" => ">",
            "approximately" or "ungefähr" => "~",
            _ => match.Groups["symbol"].Value
        };
        if (qualifier.Length == 0 && !string.IsNullOrWhiteSpace(currentQualifier) && !match.Groups["exact"].Success)
            return null;
        return LabMeasurement.TryParse(qualifier + match.Groups["number"].Value, out var value, out var qualified) && value >= 0
            ? new(value, qualified, match.Groups["unit"] is { Success: true } unit ? unit.Value.Trim() : null,
                match.Groups["basis"] is { Success: true } basis ? basis.Value : null) : null;
    }
}
