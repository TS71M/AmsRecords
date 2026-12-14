using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;
using Lib.Utilities;

namespace AmsRecords.Irrigation;

public sealed record AssistantCatchCanCorrection(int? RuntimeSeconds, string? WeatherNotes)
{
    const RegexOptions Options = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;
    const string Change = @"\s*(?:(?:please|bitte)\s+)?(?:(?:set|change|correct)\s+(?:the\s+)?|(?:ändere|setze|korrigiere)\s+(?:bitte\s+)?(?:die\s+)?)";
    const string Target = @"(?:catch[ -]can\s+)?";
    const string Separator = @"\s*(?:(?:to|auf)\s+|:\s*)";
    const string RuntimeDetail = @"(?:runtime|run time|laufzeit)" + Separator;
    const string WeatherDetail = @"(?:weather notes?|wetternotiz(?:en)?)" + Separator;
    public const string CommandPattern = "^" + Change + Target + "(?:" + RuntimeDetail + "|" + WeatherDetail + ")";
    static readonly Regex Runtime = new(@"\A" + Change + Target + RuntimeDetail + @"(?<value>[^\r\n!?]*)[.!]?\s*\z", Options);
    static readonly Regex RuntimeAndNotes = new(@"\A" + Change + Target + RuntimeDetail
        + @"(?<value>[^\r\n!?]*?)(?:,\s*|\s+)(?:and|und)\s+(?:(?:set|change|correct|setze|ändere|korrigiere)\s+)?"
        + @"(?:(?:the|die)\s+)?" + WeatherDetail + @"(?<notes>[^\r\n]*)\z", Options);
    static readonly Regex Duration = new(@"\A(?<amount>.+?)\s*(?<unit>\p{L}+)\s*[.!]?\z", Options);
    static readonly Regex Notes = new(@"\A" + Change + Target + WeatherDetail + @"(?<value>[^\r\n]*)\z", Options);

    public bool CanApply => (RuntimeSeconds.HasValue || WeatherNotes is not null)
        && RuntimeSeconds is (null or >= 1 and <= CatchCanCalibration.MaximumRuntimeSeconds)
        && (WeatherNotes is null || WeatherNotes.Length is > 0 and <= 2000);

    public static AssistantCatchCanCorrection? Read(string instruction)
    {
        var combined = RuntimeAndNotes.Match(instruction);
        if (combined.Success)
        {
            var seconds = ReadRuntime(combined.Groups["value"].Value);
            var weather = ReadNotes(combined.Groups["notes"].Value);
            return seconds.HasValue && weather is not null ? new(seconds, weather) : new(null, null);
        }

        var runtime = Runtime.Match(instruction);
        if (runtime.Success) return new(ReadRuntime(runtime.Groups["value"].Value), null);
        var notes = Notes.Match(instruction);
        return notes.Success ? new(null, ReadNotes(notes.Groups["value"].Value)) : null;
    }

    static int? ReadRuntime(string value)
    {
        var duration = Duration.Match(AssistantSpokenNumbers.NormalizeDecimals(value));
        var amountText = duration.Groups["amount"].Value.Trim().Replace(',', '.');
        decimal? amount = decimal.TryParse(amountText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var entered)
            || AgronomyQuantityNumber.TryParseFraction(amountText, out entered)
            ? entered : AssistantSpokenNumbers.ReadCardinalPhrase(amountText);
        return CatchCanCalibration.TryReadRuntime(amount, duration.Groups["unit"].Value, out var seconds) ? seconds : null;
    }

    static string? ReadNotes(string value)
    {
        var notes = value.Trim();
        return notes.Length is > 0 and <= 2000 ? notes : null;
    }
}
