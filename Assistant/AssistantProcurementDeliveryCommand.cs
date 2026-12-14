using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantProcurementDeliveryCommand
{
    public const string OrderLinkPrefix = "/Procural/ProcurementOrderDetails?purchaseOrderPubId=";
    public const string QueueLinkPrefix = "/Procural/ProcurementOrdersIndex?fieldPubId=";
    public const string Pattern = @"^\s*(?:(?:please\s+)?(?:which\s+(?:purchase\s+)?orders\s+are\s+(?:overdue|late)|"
        + @"(?:which|what)\s+(?:supplier\s+)?deliveries\s+(?:are\s+(?:overdue|late)|need\s+follow[ -]?up)|"
        + @"are\s+(?:there\s+)?any\s+(?:purchase\s+)?orders\s+(?:overdue|late)|"
        + @"(?:show|list)\s+(?:me\s+)?(?:the\s+)?overdue\s+(?:(?:purchase\s+)?orders|deliveries))"
        + @"(?:\s+(?:for\s+this\s+(?:course|field)|here))?|"
        + @"(?:bitte\s+)?(?:welche\s+bestellungen\s+sind\s+überfällig|welche\s+lieferungen\s+sind\s+überfällig|"
        + @"(?:zeig(?:e)?|liste)\s+(?:mir\s+)?(?:die\s+)?überfälligen?\s+(?:bestellungen|lieferungen))"
        + @"(?:\s+(?:für\s+diese\s+anlage|hier))?)\s*[.!?]?\s*$";

    static readonly Regex DeliveryQuestion = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public static bool Matches(string question) => question.Length <= 200 && DeliveryQuestion.IsMatch(question);
}
