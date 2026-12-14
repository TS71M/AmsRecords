using System.Text.RegularExpressions;
using Lib.Planning;

namespace AmsRecords.ApplicationPlanner;

public enum PlannerAlternativePreviewKind { None, Comparison, CostComparison }

public static class PlannerAlternativePreviewCommand
{
    public const string Instruction = @"^(?:(?:please|bitte)\s+)?(?:preview (?:this|the) alternative"
        + @"|show (?:me )?(?:the )?(?:alternative preview|(?:cost )?comparison)"
        + @"|compare (?:(?:this|the) alternative|it|this) (?:with|to|against) (?:the )?original(?: plan| programme| program)?"
        + @"|zeig(?:e)? (?:mir )?(?:den )?(?:kostenvergleich|vergleich)|(?:diese|die) alternative anzeigen"
        + @"|vergleich(?:e)? (?:(?:diese|die) alternative|sie|das) mit dem original(?:plan)?)[.!?]?$";
    public const string Cost = @"\bcost comparison\b|kostenvergleich";
    public const string MissingCostInputs = @"^(?:(?:please|bitte)\s+)?(?:which (?:products (?:are missing prices|have missing prices)|prices or pack sizes are missing|prices are missing|pack sizes are missing)"
        + @"(?: in (?:this|the) comparison)?|what (?:price or pack information|cost inputs) (?:is|are) missing(?: from (?:this|the) comparison)?"
        + @"|bei welchen produkten fehlen (?:die )?preise|welche (?:preise oder gebindegrößen|preise|gebindegrößen) fehlen(?: (?:in diesem|im) vergleich)?)[.!?]?$";
    public const string StockBalance = @"^(?:(?:please|bitte)\s+)?(?:how much (?:captured )?stock (?:will|would) (?:be left|remain) after (?:this|the) alternative(?: plan| programme| program)?"
        + @"|compare (?:the )?(?:remaining|leftover) (?:captured )?stock|wie viel (?:erfasster )?lagerbestand bleibt nach (?:dieser|der) alternative(?: übrig)?|vergleich(?:e)? (?:den )?verbleibenden lagerbestand)[.!?]?$";
    public const string ProductSupply = @"^(?:(?:please|bitte)\s+)?(?:compare (?:stock and purchases|purchase costs|costs and stock) for (?:product\s+)?"
        + @"|vergleich(?:e)? (?:lagerbestand und einkäufe|einkaufskosten|kosten und lagerbestand) für (?:das produkt\s+)?)"
        + """(?<product>"[^"\r\n]{1,150}"|[“„][^“”\r\n]{1,150}[“”]|[^?!;\r\n]{1,150}?)(?:\s+in (?:(?:this|the) alternative|dieser alternative|der alternative))?[.!?]?$""";
    static readonly Regex ProductSupplyQuestion = new(ProductSupply, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public static string? ReadProductSupply(string? question)
    {
        if (question is null || question.Length > 300 || PlannerAlternativeScheduleCommand.ReferencesAttachment(question)) return null;
        var product = ProductSupplyQuestion.Match(question.Trim()).Groups["product"].Value.Trim().Trim('"', '“', '”', '„');
        return product.Length == 0 ? null : PlanningProductNames.Key(product);
    }
    public const string PurchaseDrivers = @"^(?:(?:please|bitte)\s+)?(?:why is (?:(?:this|the) alternative|this|it) (?:cheaper|more expensive)(?: to buy)?" + OriginalCostReference
        + @"|what (?:drives|explains) (?:the )?(?:purchase cost difference|purchase savings)"
        + @"|which products (?:drive|explain) (?:the )?(?:purchase cost difference|purchase savings)"
        + @"|warum ist (?:(?:diese|die) alternative|sie|das) (?:im einkauf )?(?:günstiger|teurer)(?: als (?:der|das) original(?:plan)?)?"
        + @"|welche produkte erklären den unterschied bei den einkaufskosten)[.!?]?$";
    public const string PurchaseList = @"^(?:(?:please|bitte)\s+)?(?:what (?:do|would|will) (?:i|we) need to buy for (?:this|the) alternative"
        + @"|which products (?:would|will|does) (?:this|the) alternative buy"
        + @"|how many new packs (?:would|will|does) (?:this|the) alternative (?:need|require)"
        + @"|when (?:would|will|does) (?:this|the) alternative first use new packs"
        + @"|when (?:is|would be) the first application (?:using|that needs) new packs"
        + @"|was (?:muss|müsste|müssen|müssten) (?:ich|wir) für (?:diese|die) alternative (?:ein)?kaufen"
        + @"|wie viele neue gebinde (?:braucht|benötigt) (?:diese|die) alternative"
        + @"|wann (?:verwendet|nutzt) (?:diese|die) alternative erstmals neue gebinde)[.!?]?$";
    const string ComparedAlternative = @"(?:(?:this|the) alternative|this|it)";
    const string OriginalCostReference = @"(?: than (?:the )?original(?: plan| programme| program)?)?";
    public const string Explanation = @"^(?:(?:please|bitte)\s+)?(?:explain (?:this|the) cost comparison"
        + @"|how much (?:cheaper is (?:(?:this|the) alternative|it)|(?:would|will|does) (?:(?:this|the) alternative|it) save)"
        + @"|(?:is|would) " + ComparedAlternative + @" (?:be )?(?:(?:really )?cheaper(?: to (?:buy|apply))?|(?:less|more) expensive(?: to (?:buy|apply))?)" + OriginalCostReference
        + @"|(?:does|would|will) " + ComparedAlternative + @" (?:actually )?(?:cost (?:less|more)(?: to (?:buy|apply))?|save (?:money|on new purchases))" + OriginalCostReference
        + @"|(?:ist|wäre) (?:(?:diese|die) alternative|sie|das) (?:wirklich )?(?:(?:im einkauf|bei der anwendung) )?(?:günstiger|billiger|teurer)(?: als (?:der|das) original(?:plan)?)?"
        + @"|(?:spart|kostet) (?:(?:diese|die) alternative|sie|das) (?:(?:beim einkauf|bei der anwendung) )?(?:geld|weniger|mehr)(?: als (?:der|das) original(?:plan)?)?"
        + @"|(?:show|tell) me (?:the )?(?:estimated )?savings"
        + @"|wie viel (?:günstiger ist (?:diese|die) alternative|spart (?:diese|die) alternative)"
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
        + @"|erklär(?:e)? (?:mir )?(?:diesen|den) kostenvergleich)[.!?]?$|" + MissingCostInputs;

    public static bool AsksForMissingCostInputs(string? question) => Regex.IsMatch(question?.Trim() ?? "", MissingCostInputs,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool AsksForExplanation(string? question) => Regex.IsMatch(question?.Trim() ?? "", Explanation,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool AsksForStockBalance(string? question) => Regex.IsMatch(question?.Trim() ?? "", StockBalance,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool AsksForPurchaseDrivers(string? question) => Regex.IsMatch(question?.Trim() ?? "", PurchaseDrivers,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool AsksForPurchaseList(string? question) => Regex.IsMatch(question?.Trim() ?? "", PurchaseList,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static PlannerAlternativePreviewKind Parse(string? question)
    {
        const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        var text = question?.Trim() ?? "";
        if (!Regex.IsMatch(text, Instruction, options)) return PlannerAlternativePreviewKind.None;
        return Regex.IsMatch(text, Cost, options) ? PlannerAlternativePreviewKind.CostComparison : PlannerAlternativePreviewKind.Comparison;
    }
}
