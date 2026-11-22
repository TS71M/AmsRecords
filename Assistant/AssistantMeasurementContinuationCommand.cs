using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantMeasurementContinuationCommand
{
    public const string Pattern = @"^(?:for (?:that|the (?:earlier|previous)) (?:(?<green>green[ -]speed)|cutting[ -]height|(?<clipping>clipping[ -]volume)) (?:reading|measurement)|für (?:diese|die (?:vorherige|frühere)) (?:(?<greenGerman>Grünschnelligkeitsmessung)|Schnitthöhenmessung|(?<clippingGerman>Schnittgutmengenmessung|Schnittgutvolumenmessung)))(?:[,:]\s*|[ \t]+)(?<target>[^?\r\n]+)$";

    public static (string Kind, string Target)? Read(string question)
    {
        var match = Regex.Match(question.Trim(), Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var kind = match.Groups["green"].Success || match.Groups["greenGerman"].Success ? AssistantDraftKinds.GreenSpeed
            : match.Groups["clipping"].Success || match.Groups["clippingGerman"].Success ? AssistantDraftKinds.ClippingVolume
            : AssistantDraftKinds.CuttingHeight;
        return (kind, match.Groups["target"].Value);
    }
}
