using Lib.Planning;

namespace AmsRecords.ApplicationPlanner;

internal static class PlannerNutrientNames
{
    static readonly (string Code, string Element, string[] ExtraNames)[] OxideNames =
    [
        ("P2O5", "P", []), ("K2O", "K", ["potassium oxide", "kaliumoxid"]),
        ("MgO", "MG", ["magnesium oxide", "magnesiumoxid"]),
        ("CaO", "CA", ["calcium oxide", "calciumoxid"]), ("SO3", "S", [])
    ];

    internal static IEnumerable<string> Codes => FertilizerElementEntry.SupportedCodes.Concat(OxideNames.Select(entry => entry.Code));

    internal static IEnumerable<string> Terms(string code)
    {
        var key = CodeKey(code);
        yield return key;
        if (key.Any(char.IsAsciiDigit)) yield return string.Concat(key.Select(c => char.IsAsciiDigit(c) ? (char)('₀' + c - '0') : c));
        foreach (var name in Names(code)) yield return name;
    }

    internal static IEnumerable<string> Names(string code)
    {
        var key = CodeKey(code);
        var oxide = OxideNames.FirstOrDefault(entry => CodeKey(entry.Code) == key);
        return FertilizerElementEntry.Names(oxide.Element ?? key).Concat(oxide.ExtraNames ?? []);
    }

    static string CodeKey(string code) => FertilizerNutrientBasis.NormalizeCode(code).Replace('₃', '3').ToLowerInvariant();
}
