using Lib.Enums;
using static AmsRecords.Procural.ProcurementDtos;
using static AmsRecords.Procural.ProcurementWorkflowDtos;

namespace AmsRecords.Procural;

public sealed class ProcurementQuoteComparison
{
    private ProcurementQuoteComparison(ProcurementQuoteDto quote, ILookup<Guid, PurchaseRequisitionLineDto> requested,
        int lineCount, DateTime utcToday)
    {
        Quote = quote;
        Currency = quote.CurrencyCode.Trim().ToUpperInvariant();
        IsExpired = quote.Status == ProcurementQuoteStatus.Expired || ProcurementQuotationPolicy.IsExpired(quote.ValidUntilDate, utcToday);
        HasCompletePrices = quote.Lines.Count > 0 && quote.Lines.All(line => line.UnitPrice is >= 0) && quote.Total is >= 0;
        MatchesRequestedQuantities = quote.Lines.Count == lineCount && quote.Lines.DistinctBy(line => line.ProductPubId).Count() == lineCount
            && quote.Lines.All(line => requested[line.ProductPubId].Take(2).ToArray() is [var row] && row.Quantity == line.Quantity);
    }

    public ProcurementQuoteDto Quote { get; }
    public string Currency { get; }
    public bool IsExpired { get; }
    public bool HasCompletePrices { get; }
    public bool MatchesRequestedQuantities { get; }
    public bool Eligible => !IsExpired && HasCompletePrices && MatchesRequestedQuantities
        && Currency.Length == 3 && Currency.All(char.IsAsciiLetter)
        && Quote.Status is ProcurementQuoteStatus.Received or ProcurementQuoteStatus.Selected;

    public static ProcurementQuoteComparison[] Compare(PurchaseRequisitionDto requisition, IEnumerable<ProcurementQuoteDto> offers, DateTime utcToday)
    {
        var requested = requisition.Lines.ToLookup(line => line.ProductPubId);
        return offers.Where(quote => quote.RequisitionPubId == requisition.PubId)
            .Select(quote => new ProcurementQuoteComparison(quote, requested, requisition.Lines.Count, utcToday)).ToArray();
    }

    public static ILookup<string, ProcurementQuoteComparison> LowestByCurrency(IEnumerable<ProcurementQuoteComparison> offers)
        => offers.Where(offer => offer.Eligible).GroupBy(offer => offer.Currency, StringComparer.Ordinal)
            .SelectMany(group =>
            {
                var minimum = group.Min(offer => offer.Quote.Total!.Value);
                return group.Where(offer => offer.Quote.Total == minimum);
            }).ToLookup(offer => offer.Currency, StringComparer.Ordinal);
}
