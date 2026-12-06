using System.Text.RegularExpressions;
using AmsRecords.Ibus;

namespace AmsRecords.Assistant;

public static class AssistantOpenMeasurementCorrectionCommand
{
    const string EnglishLead = @"(?:please[ \t]+)?(?:correct|change|set|update)[ \t]+(?:(?:the|this)[ \t]+)?(?:saved[ \t]+)?";
    const string GermanLead = @"(?:bitte[ \t]+)?(?:korrigiere|ändere|setze)[ \t]+(?:bitte[ \t]+)?";
    const string Ones = @"one|two|three|four|five|six|seven|eight|nine|eins?|zwei|drei|vier|fünf|sechs|sieben|acht|neun";
    const string Cardinal = @"(?:" + Ones + @"|ten|eleven|twelve|zehn|elf|zwölf)";
    const string Number = @"(?:\d+(?:[.,]\d+)?|" + Cardinal
        + @"(?:[ \t]+(?:and[ \t]+a[ \t]+half|und[ \t]+ein[ \t]+halb|(?:point|komma)[ \t]+(?:" + Ones + @"|zero|null)))?)";
    const string Length = @"(?:m|cm|mm|met(?:re|er)s?|zentimeter|centimet(?:re|er)s?|millimet(?:re|er)s?)";
    const string Inches = @"(?:in|inch(?:es)?|zoll)";
    const string Feet = @"(?:ft|feet|foot|fuß)";
    const string Volume = @"(?:l|ml|cl|dl|lit(?:re|er)s?|millilit(?:re|er)s?|centilit(?:re|er)s?|zentiliter|decilit(?:re|er)s?|deziliter|(?:US|imperial)[ \t]+gallons?)";
    const RegexOptions Words = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    static readonly string GreenSpeedPrefix = Prefix(@"green[ -]speed(?:[ \t]+(?:measurement|reading))?|roll[ \t]+distance",
        @"die[ \t]+(?:gespeicherte[ \t]+)?grün(?:schnelligkeit|geschwindigkeit)|die[ \t]+rollweite");
    static readonly string CuttingHeightPrefix = Prefix(@"cutting[ -]height(?:[ \t]+(?:measurement|reading))?",
        @"die[ \t]+(?:gespeicherte[ \t]+)?schnitthöhe");
    static readonly string ClippingVolumePrefix = Prefix(@"clipping[ \t]+volume|collected[ \t]+volume",
        @"das[ \t]+(?:gespeicherte[ \t]+)?schnittgutvolumen");

    // Omit a retained attachment only when the command supplies its own reading.
    // The API performs the authoritative quantity and unit checks.
    public static string GreenSpeedPattern { get; } = AttachmentPattern(GreenSpeedPrefix,
        $@"(?:{Length}|{Inches}|{Feet}(?:[ \t]+(?:(?:and|und)[ \t]+)?{Number}[ \t]*{Inches})?)");
    public static string CuttingHeightPattern { get; } = AttachmentPattern(CuttingHeightPrefix, $@"(?:{Length}|{Inches}|{Feet})");
    public static string ClippingVolumePattern { get; } = AttachmentPattern(ClippingVolumePrefix, Volume);

    public const int MaximumLength = 450;

    public static bool HasExplicitReading(string question, string module)
    {
        var pattern = module switch
        {
            ModuleAccessCatalog.GreenSpeed => GreenSpeedPattern,
            ModuleAccessCatalog.CuttingHeight => CuttingHeightPattern,
            ModuleAccessCatalog.ClippingVolume => ClippingVolumePattern,
            _ => null
        };
        return question.Length <= MaximumLength && pattern is not null && Regex.IsMatch(question, pattern, Words);
    }

    public static string? Read(string instruction, string module)
    {
        var prefix = module switch
        {
            ModuleAccessCatalog.GreenSpeed => GreenSpeedPrefix,
            ModuleAccessCatalog.CuttingHeight => CuttingHeightPrefix,
            ModuleAccessCatalog.ClippingVolume => ClippingVolumePrefix,
            _ => null
        };
        if (instruction.Length > MaximumLength || prefix is null) return null;
        var command = Regex.Match(instruction, $@"\A{prefix}(?<reading>[^\r\n]+)\z", Words);
        return command.Success ? command.Groups["reading"].Value : null;
    }

    static string Prefix(string englishTarget, string germanTarget)
        => $@"[ \t]*(?:{EnglishLead}(?:{englishTarget}|reading)[ \t]+to|{GermanLead}(?:{germanTarget}|(?:den|diesen)[ \t]+messwert)[ \t]+auf)[ \t]+";

    static string AttachmentPattern(string prefix, string unit) => $@"^{prefix}{Number}[ \t]*{unit}[ \t]*[.!]?[ \t]*$";
}
