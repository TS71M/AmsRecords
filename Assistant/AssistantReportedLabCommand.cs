using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;
using Lib.Enums;
using Lib.Lookups;
using Lib.Lookups.WaterTests;
using Lib.Utilities;
using UnitId = Lib.Enums.Units;

namespace AmsRecords.Assistant;

public static class AssistantReportedLabCommand
{
    public const string InitialPattern =
        @"^\s*(?:(?:please\s+)?(?:analy[sz]e|interpret|review|compare(?=[^:\r\n]{1,100}\bMLSN\b))\s+(?:these|the following)\s+(?<family>soil|(?:irrigation\s+)?water)\s+(?:results?|readings?|reports?|tests?)"
        + @"|(?:bitte\s+)?(?:analysiere|prüfe|interpretiere|vergleiche(?=[^:\r\n]{1,100}\bMLSN\b))\s+(?:diese|die folgenden)\s+(?<german>boden|(?:bewässerungs)?wasser)(?:ergebnisse?|messwerte?|berichte?|analysen?|tests?))"
        + @"(?:\s+(?<mlsn>(?:using|with|against)\s+(?:the\s+)?MLSN(?:\s+(?:minimums?|guidelines?))?|(?:nach|mit)\s+(?:den\s+)?MLSN(?:[-\s]+(?:richtwerten|minima))?))?"
        + @"\s*(?::\s*(?<readings>[\s\S]*?)|[.!?]?)\s*$";
    public const string FollowUpPattern =
        @"^\s*(?:for (?:those|the reported) (?<family>soil|(?:irrigation )?water) (?:results|readings)|für (?:diese|die genannten) (?<german>boden|(?:bewässerungs)?wasser)(?:ergebnisse|messwerte|werte))\s*[,:]\s*(?<readings>[\s\S]+?)\s*$";

    public const string MehlichMethodPattern = @"Mehlich(?:(?=[123])|[ \t]*[-‑–][ \t]*|[ \t]+)(?<variant>[123]|one|two|three|eins|zwei|drei)";
    public const string SoilMethodReplyPattern = @"^\s*(?<method>" + MehlichMethodPattern
        + @"|M[123]|Olsen|Bray[ -]?(?:P[ -]?)?[12]|CAL|DL|Morgan|modified Morgan)\s*[.!]?\s*$";
    const string LiteralAmount = @"[0-9]{1,10}(?:[.,][0-9]{1,6})?";
    const string SpokenAmount = @"(?:[0-9]{1,10}|" + AssistantSpokenNumbers.CardinalPhrasePattern + @")[ \t]+(?:point|komma)[ \t]+(?:"
        + AssistantSpokenNumbers.DigitPattern + @")(?:[ \t]+(?:" + AssistantSpokenNumbers.DigitPattern + @")){0,5}";
    public const string LabAmountPattern = "(?<amount>" + SpokenAmount + "|" + LiteralAmount + "|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    public const string LabRelationPattern = @"(?<relation><=?|>=?|[≤≥]|(?<lt>less[ \t]+than|unter|weniger[ \t]+als)[ \t]+"
        + @"|(?<le>at[ \t]+most|höchstens)[ \t]+|(?<gt>more[ \t]+than|über|mehr[ \t]+als)[ \t]+"
        + @"|(?<ge>at[ \t]+least|mindestens)[ \t]+)?";
    public static readonly string SpokenWaterConcentrationUnits = SpokenUnitNames(UnitId.water_mgl, UnitId.water_ugl, UnitId.water_gl);
    public static readonly string WaterConductivityReplyPattern = @"^[ \t]*(?:(?:it (?:was|is)|es (?:waren|war|sind|ist))[ \t]+)?"
        + LabAmountPattern + @"[ \t]*(?<unit>[uµμm]S[ \t]*/[ \t]*cm|[dm]?S[ \t]*/[ \t]*m|"
        + SpokenUnitNames(UnitId.ec_dsm, UnitId.ec_mscm, UnitId.ec_msm, UnitId.ec_sm, UnitId.ec_uscm)
        + @")(?:[ \t]+(?:at|bei)[ \t]+(?:25|twenty[- ]five|fünfundzwanzig)[ \t]*(?:°?[ \t]*C|degrees[ \t]+Celsius|Grad[ \t]+Celsius))?[ \t]*[.!]?[ \t]*$";
    public static readonly string WaterCationReplyPattern =
        @"^[ \t]*(?<correction>(?:corrected|korrigiert(?:e|er)?)[ \t]+)?(?<subject>(?<ion>sodium|natrium|Na[2₂]O|Na|calcium|kalzium|CaO|Ca|magnesium|Mg)\b"
        + @"[ \t]*(?:\([ \t]*(?:(?:as|als)[ \t]+)?(?:Na[2₂]O|Na|CaO|Ca|Mg)[ \t]*\)|(?:as|als)[ \t]+(?:Na[2₂]O|Na|CaO|Ca|Mg)\b)?"
        + @")[ \t]*[:=]?[ \t]*" + LabAmountPattern + @"[ \t]*(?<unit>[µμum]?g[ \t]*/[ \t]*l|"
        + SpokenWaterConcentrationUnits + @")[ \t]*[.!]?[ \t]*$";
    public const string SoilMlsnElementPattern = @"(?:(?<P>phosphorus|phosphor|P)|(?<K>potassium|kalium|K)|(?<Ca>calcium|kalzium|Ca)"
        + @"|(?<Mg>magnesium|Mg)|(?<S>sul(?:f|ph)ur|schwefel|S))(?![\p{L}\p{N}])";
    public static readonly string SoilMlsnReadingReplyPattern = @"^[ \t]*" + SoilMlsnElementPattern + @"[ \t]*[:=]?[ \t]*"
        + LabRelationPattern + @"[ \t]*"
        + LabAmountPattern + @"[ \t]*(?<unit>(?:m|[µμu])?g[ \t]*/[ \t]*kg|ppm|"
        + SpokenUnitNames(UnitId.soil_mgkg, UnitId.soil_gkg, UnitId.soil_ugkg, UnitId.soil_ppm) + @")[ \t]*[.!]?[ \t]*$";
    public static readonly string WaterAlkalinityReplyPattern =
        @"^[ \t]*(?:(?:corrected|korrigiert(?:e|er)?)[ \t]+)?(?:(?<endpoint>"
        + string.Join("|", WaterTestCatalog.LabAliases(WaterAlkalinity.ResultCode)
            .Select(alias => Regex.Escape(alias).Replace(@"\ ", @"[ \t]+").Replace(@"\.", "[.,]").Replace("4,3", "4[.,]3")))
        + @"|(?:acid capacity to|säurekapazität bis)[ \t]+pH[ \t]+(?:four point three|vier komma drei))|(?:total[ \t]+)?alkalinity|(?:gesamt)?alkalinität)"
        + @"[ \t]*[:=]?[ \t]*(?<relation><=?|>=?|[≤≥])?[ \t]*" + LabAmountPattern
        + @"[ \t]*(?:(?<acid>mmol[ \t]*/[ \t]*l|(?:millimoles?[ \t]+per[ \t]+lit(?:re|er)|millimol[ \t]+pro[ \t]+liter))"
        + @"|(?:mg[ \t]*/[ \t]*l|milligrams?[ \t]+per[ \t]+lit(?:re|er)|milligramm[ \t]+pro[ \t]+liter)[ \t]+(?:as|als)[ \t]+(?:CaCO[3₃]|calcium[ \t]+carbonate|kalziumkarbonat|calciumcarbonat))[ \t]*[.!]?[ \t]*$";
    public const string NitrateNitrogenBasisPattern = @"NO[3₃][- ]N|N|nitrate[ -]nitrogen|nitrat[ -]?stickstoff";
    public const string NitrateIonBasisPattern = @"NO[3₃]|nitrate[ \t]+ion|nitration";
    public const string WaterNitrateBasisReplyPattern = @"^[ \t]*(?:(?:reported[ \t]+|angegeben[ \t]+)?(?:as|als)[ \t]+)?"
        + @"(?:(?<nitrogen>" + NitrateNitrogenBasisPattern + ")|" + NitrateIonBasisPattern + @")[ \t]*[.!]?[ \t]*$";
    public static readonly string SpokenLabEvidencePattern = @"(?<![\p{L}\d])(?:" + SpokenAmount + "|"
        + AssistantSpokenNumbers.CardinalPhrasePattern + @")[ \t]+(?:(?:[µμum]?g[ \t]*/[ \t]*(?:kg|l)|ppm|[uµμm]S[ \t]*/[ \t]*cm|[dm]?S[ \t]*/[ \t]*m)|"
        + SpokenUnitNames(UnitId.soil_mgkg, UnitId.soil_gkg, UnitId.soil_ugkg, UnitId.soil_ppm,
            UnitId.water_mgl, UnitId.water_ugl, UnitId.water_gl, UnitId.ec_dsm, UnitId.ec_mscm, UnitId.ec_msm, UnitId.ec_sm, UnitId.ec_uscm)
        + @")(?![\p{L}\d])";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Initial = new(InitialPattern, Options);
    static readonly Regex FollowUp = new(FollowUpPattern, Options);
    static readonly Regex SpokenLabEvidence = new(SpokenLabEvidencePattern, Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex SoilMethodReply = new(SoilMethodReplyPattern, Options);
    static readonly Regex WaterConductivityReply = new(WaterConductivityReplyPattern, Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex WaterCationReply = new(WaterCationReplyPattern, Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex WaterAlkalinityReply = new(WaterAlkalinityReplyPattern, Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex SoilMlsnReadingReply = new(SoilMlsnReadingReplyPattern, Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex WaterNitrateBasisReply = new(WaterNitrateBasisReplyPattern, Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex NumericLabAmount = new(@"\A" + LiteralAmount + @"\z", Options);
    static readonly Regex EvidenceSeparator = new(@"[;\r\n]|,(?=[ \t]*\p{L})", Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex SoilEvidenceCorrection = new(@"\A(?:(?:corrected|korrigiert(?:e|er)?)[ \t]+)",
        Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex WaterEvidenceConductivity = new(
        @"\A(?<label>(?:(?:corrected|korrigiert(?:e|er)?)[ \t]+)?(?:ECw?|(?:electrical[ \t]+)?conductivity|(?:elektrische[ \t]+)?leitf(?:ä|ae)higkeit))"
        + @"[ \t]+(?:at|bei)[ \t]+(?:25|twenty[- ]five|fünfundzwanzig)[ \t]*(?:°?[ \t]*C|degrees[ \t]+Celsius|Grad[ \t]+Celsius)"
        + @"(?:[ \t]*[:=][ \t]*|[ \t]+)(?<reading>[^\r\n]+)\z", Options, TimeSpan.FromMilliseconds(100));
    public const int WaterReplyMaxLength = 160;
    public const int SoilResumeMaxLength = 80;
    public const string WaterResumePrefixPattern = @"^[ \t]*(?:water[ \t]+reading|wasserwert)[ \t]*:[ \t]*";
    public const string SoilResumePrefixPattern = @"^[ \t]*(?:soil[ \t]+method|extraktionsmethode)[ \t]*:[ \t]*";
    static readonly Regex WaterResumePrefix = new(WaterResumePrefixPattern, Options);
    static readonly Regex SoilResumePrefix = new(SoilResumePrefixPattern, Options);

    public static bool CarriesReadings(string text)
    {
        return HasMeasuredValues(MatchInitial(text).Groups["readings"].Value) || MatchFollowUp(text).Success;
    }

    public static bool HasMeasuredValues(string readings)
        => readings.Any(char.IsAsciiDigit) || SpokenLabEvidence.IsMatch(readings);

    public static string NormalizeSpokenEvidence(string text, bool water)
    {
        var result = new System.Text.StringBuilder(text.Length);
        var start = 0;
        foreach (Match separator in EvidenceSeparator.Matches(text))
        {
            result.Append(NormalizeReading(text[start..separator.Index])).Append(separator.Value);
            start = separator.Index + separator.Length;
        }
        return result.Append(NormalizeReading(text[start..])).ToString();

        string NormalizeReading(string original)
        {
            var reading = original.Trim();
            if (reading.Length == 0 || reading.Length > WaterReplyMaxLength) return original;
            if (!water)
            {
                var correction = SoilEvidenceCorrection.Match(reading);
                if (ReadLabUnitReply(reading[correction.Length..], SoilMlsnReadingReply, UnitTypes.SoilConcentration) is { } soil
                    && (IsSpokenReading(soil.Match) || soil.Match.Groups["relation"].Value.Any(char.IsLetter)))
                    return correction.Value + FormatSoilReading(soil);
                return original;
            }
            if (WaterEvidenceConductivity.Match(reading) is { Success: true } ec
                && ReadLabUnitReply(ec.Groups["reading"].Value, WaterConductivityReply, UnitTypes.SoilEc) is { } conductivity
                && IsSpokenReading(conductivity.Match))
                return $"{ec.Groups["label"].Value} at 25 °C: {conductivity.Amount} {conductivity.Unit}";
            if (ReadLabUnitReply(reading, WaterCationReply, UnitTypes.WaterMassConcentration) is { } cation
                && IsSpokenReading(cation.Match))
                return $"{cation.Match.Groups["correction"].Value}{cation.Match.Groups["subject"].Value.Trim()}: {cation.Amount} {cation.Unit}";
            return original;
        }

        static bool IsSpokenReading(Match match)
            => !NumericLabAmount.IsMatch(match.Groups["amount"].Value)
                || !match.Groups["unit"].Value.Contains('/') && match.Groups["unit"].Value.Contains(' ');
    }
    public static Match MatchInitial(string text) => text.Length <= 4000 ? Initial.Match(text) : Match.Empty;
    public static Match MatchFollowUp(string text) => text.Length <= 4000 ? FollowUp.Match(text) : Match.Empty;
    public static string? ReadSoilMethodReply(string text) => text.Length <= 60 && SoilMethodReply.Match(text) is { Success: true } reply
        ? reply.Groups["variant"] is { Success: true } variant ? "Mehlich-" + MehlichVariant(variant.Value) : reply.Groups["method"].Value
        : null;

    public static string? ReadWaterConductivityReply(string text)
        => ReadLabUnitReply(text, WaterConductivityReply, UnitTypes.SoilEc) is { } reply
            ? $"Corrected EC at 25 °C: {reply.Amount} {reply.Unit}" : null;

    public static string? ReadWaterResumeReply(string text)
        => text.Length <= WaterReplyMaxLength && WaterResumePrefix.Match(text) is { Success: true } prefix ? text[prefix.Length..] : null;

    public static bool? ReadWaterNitrateBasisReply(string text)
        => text.Length <= WaterReplyMaxLength && WaterNitrateBasisReply.Match(text) is { Success: true } reply
            ? reply.Groups["nitrogen"].Success : null;

    public static (string Element, string Reading)? ReadSoilMlsnReadingReply(string text)
    {
        if (ReadLabUnitReply(text, SoilMlsnReadingReply, UnitTypes.SoilConcentration) is not { } reply) return null;
        return (SoilElement(reply.Match), "Corrected " + FormatSoilReading(reply));
    }

    static string SoilElement(Match match) => new[] { "P", "K", "Ca", "Mg", "S" }.First(code => match.Groups[code].Success);

    static string FormatSoilReading((Match Match, string Amount, string Unit) reading)
    {
        var (match, amount, unit) = reading;
        return $"{SoilElement(match)}: {ReadLabRelation(match)}{amount} {unit}";
    }

    public static string ReadLabRelation(Match match) => match.Groups["lt"].Success ? "<" : match.Groups["le"].Success ? "≤"
        : match.Groups["gt"].Success ? ">" : match.Groups["ge"].Success ? "≥" : match.Groups["relation"].Value;

    public static string? ReadWaterAlkalinityReply(string text)
    {
        if (ReadLabAmount(text, WaterAlkalinityReply) is not { } result) return null;
        var value = result.Match.Groups["relation"].Value + result.Amount;
        return result.Match.Groups["acid"].Success
            ? result.Match.Groups["endpoint"].Success ? $"Corrected acid capacity to pH 4.3: {value} mmol/L" : null
            : $"Corrected alkalinity: {value} mg/L as CaCO3";
    }

    public static string? ReadSoilResumeReply(string text)
        => text.Length <= SoilResumeMaxLength && SoilResumePrefix.Match(text) is { Success: true } prefix ? text[prefix.Length..] : null;

    public static (string Code, string Reading)? ReadWaterCationReply(string text)
    {
        if (ReadLabUnitReply(text, WaterCationReply, UnitTypes.WaterMassConcentration) is not { } reply) return null;
        var code = reply.Match.Groups["ion"].Value.ToLowerInvariant() switch
        {
            "sodium" or "natrium" or "na2o" or "na₂o" or "na" => "sodium_na2o",
            "calcium" or "kalzium" or "cao" or "ca" => "calcium_cao",
            _ => "magnesium_mg"
        };
        return (code, $"Corrected {reply.Match.Groups["subject"].Value.Trim()}: {reply.Amount} {reply.Unit}");
    }

    static (Match Match, string Amount, string Unit)? ReadLabUnitReply(string text, Regex pattern, UnitTypes type)
    {
        if (ReadLabAmount(text, pattern) is not { } result) return null;
        var (reply, amount) = result;
        var unit = ResolveLabUnit(reply.Groups["unit"].Value, type);
        return unit is null ? null : (reply, amount, unit.Symbol);
    }

    public static AgronomyUnitDefinition? ResolveLabUnit(string text, UnitTypes type)
    {
        var unit = Regex.Replace(text, @"[ \t]+", " ");
        return AgronomyUnitCatalog.FindLabUnit(unit, type) ?? AgronomyUnitCatalog.All.SingleOrDefault(candidate =>
            candidate.Type == type && candidate.Name.Equals(unit, StringComparison.OrdinalIgnoreCase));
    }

    static (Match Match, string Amount)? ReadLabAmount(string text, Regex pattern)
    {
        if (text.Length > WaterReplyMaxLength || text.Contains('\n') || text.Contains('\r')
            || pattern.Match(text) is not { Success: true } reply) return null;
        return NormalizeLabAmount(reply.Groups["amount"].Value) is { } amount ? (reply, amount) : null;
    }

    public static string? NormalizeLabAmount(string value)
    {
        var amount = AssistantSpokenNumbers.NormalizeDecimals(value);
        if (!NumericLabAmount.IsMatch(amount))
            return AssistantSpokenNumbers.ReadCardinalPhrase(amount)?.ToString(CultureInfo.InvariantCulture);
        if (amount == value || LabMeasurement.TryParse(amount, out _, out _)) return amount;

        // A spoken decimal marker resolves grouping ambiguity in the generated numeral.
        return decimal.TryParse(amount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var exact)
            ? LabMeasurement.FormatInvariantBound(exact, "") : null;
    }

    static string SpokenUnitNames(params UnitId[] units)
        => string.Join("|", units.Select(AgronomyUnitCatalog.Get)
            .SelectMany(unit => unit.Aliases.Append(unit.Name))
            .Where(alias => alias.Contains(' ') && alias.All(character => char.IsLetter(character) || character == ' '))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(alias => alias.Length)
            .Select(alias => string.Join(@"[ \t]+", alias.Split(' ').Select(Regex.Escape))));

    public static string MehlichVariant(string text) => text.ToLowerInvariant() switch
    {
        "one" or "eins" => "1", "two" or "zwei" => "2", "three" or "drei" => "3", _ => text
    };
}
