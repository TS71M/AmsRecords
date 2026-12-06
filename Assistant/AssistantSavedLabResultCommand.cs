using System.Globalization;
using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public enum AssistantLabResultFamily { Any, Soil, Water }

public static class AssistantSavedLabResultCommand
{
    public const string QuestionPattern = @"^(?:(?:please|bitte)\s+)?(?:open (?:the )?saved (?:(?<family>soil|(?:irrigation )?water|lab) )?(?:report|result)(?: you used|(?=\s+(?:from|dated)\s))|öffne den gespeicherten (?<german>bodenbericht|wasserbericht|laborbericht)(?: aus (?:der|deiner) analyse)?)(?:\s+(?:from|dated|vom)\s+(?<date>\d{4}-\d{2}-\d{2}|\d{1,2}\.\d{1,2}\.\d{4}|\p{L}+\.?\s+\d{1,2},?\s+\d{4}|\d{1,2}\.?\s+\p{L}+\.?,?\s+\d{4}))?[.!?]?$";
    public const string AnalyzeOpenResultPattern = @"^(?:(?:"
        + AssistantSavedLabAdviceCommand.EnglishReviewLead + @"|(?:please\s+)?summari[sz]e)\s+(?:(?:this|these)\s+saved|(?:this|these|the)\s+(?:open|current|displayed)(?:\s+saved)?)\s+"
        + @"(?:(?<english>soil|water|irrigation\s+water|lab(?:oratory)?)\s+)?(?:report|results?|test)"
        + @"|(?:bitte\s+)?(?:analysiere|interpretiere|prüfe)\s+(?:diesen|dieses|diese|den|das|die)\s+(?:gespeicherten?|geöffneten?|angezeigten?)\s+"
        + @"(?:(?<german>boden|wasser|bewässerungswasser|labor)[ -]?)?(?:bericht|ergebnisse?|test|analyse))"
        + @"(?:" + AssistantSavedLabAdviceCommand.Recommendation
        + @"|(?:\s+and\s+|[.,]\s*)(?:what\s+would\s+you\s+recommend|recommend\s+(?:practical\s+)?next\s+steps)"
        + @"|\s+und\s+empfiehl\s+mir\s+die\s+nächsten\s+schritte)?[.!?]?$";

    public static AssistantLabResultFamily? ReadOpenResultAnalysis(string question)
    {
        if (question.Length > 500 || question.Contains('\n') || question.Contains('\r')) return null;
        var match = Regex.Match(question.Trim(), AnalyzeOpenResultPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var family = match.Groups["english"].Success ? match.Groups["english"].Value : match.Groups["german"].Value;
        return family.ToLowerInvariant() switch
        {
            "soil" or "boden" => AssistantLabResultFamily.Soil,
            var water when water.EndsWith("water", StringComparison.Ordinal) || water.EndsWith("wasser", StringComparison.Ordinal)
                => AssistantLabResultFamily.Water,
            _ => AssistantLabResultFamily.Any
        };
    }

    public static (AssistantLabResultFamily Family, DateOnly? Date, bool InvalidDate)? Read(string question)
    {
        var match = Regex.Match(question.Trim(), QuestionPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var family = match.Groups["family"].Success ? match.Groups["family"].Value : match.Groups["german"].Value;
        var selectedFamily = family.ToLowerInvariant() switch
        {
            "soil" or "bodenbericht" => AssistantLabResultFamily.Soil,
            "water" or "irrigation water" or "wasserbericht" => AssistantLabResultFamily.Water,
            _ => AssistantLabResultFamily.Any
        };
        var date = match.Groups["date"];
        if (!date.Success) return (selectedFamily, null, false);
        string[] formats = ["yyyy-MM-dd", "d.M.yyyy", "MMMM d, yyyy", "MMMM d yyyy", "d MMMM yyyy", "d. MMMM yyyy",
            "MMM d, yyyy", "MMM d yyyy", "d MMM yyyy", "d. MMM yyyy"];
        foreach (var culture in new[] { CultureInfo.GetCultureInfo("en-US"), CultureInfo.GetCultureInfo("de-DE") })
            if (DateOnly.TryParseExact(date.Value, formats, culture, DateTimeStyles.AllowWhiteSpaces, out var parsed))
                return (selectedFamily, parsed, false);
        return (selectedFamily, null, true);
    }

    public static IReadOnlyList<AssistantSavedLabResultSourceDto> Select(Guid field, AssistantLabResultFamily family,
        IReadOnlyList<AssistantSavedLabResultSourceDto> results, DateOnly? date = null)
        => results.Where(result => field != Guid.Empty && result.FieldPubId == field && result.ResultPubId != Guid.Empty
                && (!date.HasValue || date == result.LabResultDate)
                && (family == AssistantLabResultFamily.Any || result.IsWater == (family == AssistantLabResultFamily.Water)))
            .DistinctBy(result => (result.ResultPubId, result.IsWater)).Take(2).ToArray();
}
