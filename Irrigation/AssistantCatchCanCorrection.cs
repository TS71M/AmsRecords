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
    static readonly Regex Duration = new(@"\A(?<amount>.+?)\s*(?<unit>\p{L}+)\s*[.!]?\z", Options);
    static readonly Regex Notes = new(@"\A" + Change + Target + WeatherDetail + @"(?<value>[^\r\n]*)\z", Options);

    public static AssistantCatchCanCorrection? Read(string instruction)
    {
        var runtime = Runtime.Match(instruction);
        if (runtime.Success)
        {
            var duration = Duration.Match(AssistantSpokenNumbers.NormalizeDecimals(runtime.Groups["value"].Value));
            var amountText = duration.Groups["amount"].Value.Trim().Replace(',', '.');
            decimal? amount = decimal.TryParse(amountText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var entered)
                || AgronomyQuantityNumber.TryParseFraction(amountText, out entered)
                ? entered : AssistantSpokenNumbers.ReadCardinal(amountText);
            return new(CatchCanCalibration.TryReadRuntime(amount, duration.Groups["unit"].Value, out var seconds) ? seconds : null, null);
        }

        var notes = Notes.Match(instruction);
        if (!notes.Success) return null;
        var value = notes.Groups["value"].Value.Trim();
        return new(null, value.Length is > 0 and <= 2000 ? value : null);
    }
}
