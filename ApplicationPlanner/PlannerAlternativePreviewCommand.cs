using System.Text.RegularExpressions;

namespace AmsRecords.ApplicationPlanner;

public enum PlannerAlternativePreviewKind { None, Comparison, CostComparison }

public static class PlannerAlternativePreviewCommand
{
    public const string Instruction = @"^(?:(?:please|bitte)\s+)?(?:preview (?:this|the) alternative"
        + @"|show (?:me )?(?:the )?(?:alternative preview|(?:cost )?comparison)|compare (?:this|the) alternative with (?:the )?original"
        + @"|zeig(?:e)? (?:mir )?(?:den )?(?:kostenvergleich|vergleich)|(?:diese|die) alternative anzeigen)[.!?]?$";
    public const string Cost = @"\bcost comparison\b|kostenvergleich";
    public const string Explanation = @"^(?:(?:please|bitte)\s+)?(?:explain (?:this|the) cost comparison"
        + @"|which products (?:are missing prices|have missing prices)(?: in (?:this|the) comparison)?"
        + @"|how much stock (?:would|will|does) (?:this|the) alternative use"
        + @"|which products (?:would|will|does) (?:this|the) alternative (?:use|buy)"
        + @"|how many new packs (?:would|will|does) (?:this|the) alternative (?:need|require)"
        + @"|when (?:would|will|does) (?:this|the) alternative (?:first use new packs|last use (?:captured )?stock)"
        + @"|when (?:is|would be) the (?:first application (?:using|that needs) new packs|last application using (?:captured )?stock)"
        + @"|(?:does|will) (?:this|the) alternative (?:keep|preserve) (?:the )?(?:same )?annual nitrogen"
        + @"|what (?:is|are) (?:this|the) alternative['’]s (?:nitrogen totals?|growth cutoff)"
        + @"|wie viel lagerbestand (?:verwendet|nutzt|braucht) (?:diese|die) alternative"
        + @"|wie viele neue gebinde (?:braucht|benötigt) (?:diese|die) alternative"
        + @"|wann (?:verwendet|nutzt) (?:diese|die) alternative (?:erstmals neue gebinde|zuletzt (?:den )?lagerbestand)"
        + @"|behält (?:diese|die) alternative (?:die )?(?:gleiche )?jährliche stickstoffmenge"
        + @"|erklär(?:e)? (?:mir )?(?:diesen|den) kostenvergleich|bei welchen produkten fehlen (?:die )?preise)[.!?]?$";

    public static bool AsksForExplanation(string? question) => Regex.IsMatch(question?.Trim() ?? "", Explanation,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static PlannerAlternativePreviewKind Parse(string? question)
    {
        const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        var text = question?.Trim() ?? "";
        if (!Regex.IsMatch(text, Instruction, options)) return PlannerAlternativePreviewKind.None;
        return Regex.IsMatch(text, Cost, options) ? PlannerAlternativePreviewKind.CostComparison : PlannerAlternativePreviewKind.Comparison;
    }
}
