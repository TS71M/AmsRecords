using System.Globalization;
using Lib.Planning;

namespace AmsRecords.ApplicationPlanner;

public static class PlannerAlternativeCostReadout
{
    public const string PreviewRequired = "Preview the stock-first alternative to see its cost comparison.";

    public static string StatusLabel(string status) => status switch
    {
        "CheaperStockFirstProposal" => "Cheaper stock-first proposal",
        "NoCheaperStockFirstProposal" => "No cheaper stock-first proposal found.",
        "SourceCostIncomplete" => "The original programme cannot be priced completely. Review captured prices, units and packaging.",
        "ReviewStockProductInputs" => "Review captured prices, units and verified analyses for products with stock.",
        "NoEligibleStockFirstProposal" => "No eligible stock-first proposal could be priced.",
        "IncompletePriceUnitsStockOrAnalysis" => "Incomplete captured price, units, stock or verified analysis",
        "TooManyStockProducts" => "Stock allocation requires more than twelve products. Review a smaller set.",
        "IncompleteCostOrPrecision" => "Incomplete pricing or nitrogen outside rounding tolerance",
        "UnsupportedScheduleOrUnits" => "Unsupported schedule or units",
        _ => "Compared"
    };

    public static string? MissingInputLabel(bool missingUnitPrice, bool missingPackSize, string? unit, Func<string, string> translate)
    {
        if (missingUnitPrice)
            return KnownUnit(unit) is { } priceUnit
                ? string.Format(CultureInfo.CurrentCulture, translate("Captured unit price per {0} is missing."), priceUnit)
                : translate("Captured unit price is missing.");
        return missingPackSize ? translate("Captured pack size is missing.") : null;
    }

    static string? KnownUnit(string? unit)
        => ApplicationProductCostCalculator.SameDimensionPackUnitFactor(unit, unit).HasValue ? unit?.Trim() : null;

    public static string Format(PlannerNitrogenAlternativeCostDto comparison, Func<string, string> translate,
        PlannerNitrogenAlternativeOptionsDto? options = null)
    {
        var result = comparison.Result;
        string Amount(decimal? value) => value?.ToString("N2") ?? translate("Unknown");
        string Compare(string label, decimal? original, decimal? alternative, decimal? saving) =>
            string.Format(CultureInfo.CurrentCulture, translate("{0}. Original {1}, alternative {2}, saving {3}."),
                translate(label), Amount(original), Amount(alternative), Amount(saving));

        var answer = new List<string>
        {
            translate(StatusLabel(result.Status)).TrimEnd('.') + ".",
            Compare("Estimated new-pack purchases", result.Source.PurchaseCost, result.Proposed?.PurchaseCost, result.PurchaseSavings),
            Compare("Material value consumed", result.Source.MaterialCost, result.Proposed?.MaterialCost, result.MaterialSavings)
        };
        if (result.Schedule is { } schedule)
        {
            answer.Add(string.Format(CultureInfo.CurrentCulture,
                translate("Annual nitrogen was {0} in the original programme and is {1} in the alternative, in grams of nitrogen per square metre."),
                schedule.SourceAnnualNitrogen.ToString("0.#########"), schedule.ProposedAnnualNitrogen.ToString("0.#########")));
            if (options is { FindCheaper: true })
            {
                answer.Add(string.Format(CultureInfo.CurrentCulture,
                    translate("Applications are scheduled every {0} days. The nitrogen dose scales with growth potential. Dates below {1} percent receive no nitrogen."),
                    options.IntervalDays, options.CutoffPercent.ToString("0.##")));
            }
        }
        if (result.Proposed is { } proposed)
        {
            var supplies = proposed.Lines.Where(line => line.Packs.HasValue && line.PurchaseCost.HasValue && line.RequiredQuantity > 0)
                .OrderBy(line => ProductName(line.ProductId), StringComparer.CurrentCultureIgnoreCase).Take(6).ToArray();
            foreach (var line in supplies.Take(5))
            {
                var sources = new List<string>();
                if (KnownUnit(line.PriceUnit) is { } unit)
                {
                    if (line.StockUsed > 0)
                        sources.Add(SupplyAmount("{0} {1} from captured stock", line.StockUsed, unit));
                    if (line.CommittedPackUsed is > 0 and var committed)
                        sources.Add(SupplyAmount("{0} {1} from packs already planned", committed, unit));
                }
                if (sources.Count > 0)
                    answer.Add(string.Format(CultureInfo.CurrentCulture, translate("For {0}, the alternative uses {1}."), ProductName(line.ProductId),
                        string.Join(", ", sources)));
                if (line.Packs is > 0 and var packs)
                    answer.Add(string.Format(CultureInfo.CurrentCulture, translate(packs == 1
                        ? "The alternative requires {0} new pack of {1}." : "The alternative requires {0} new packs of {1}."), packs, ProductName(line.ProductId)));
            }
            if (comparison.SupplyDates is { Count: > 0 } dates)
            {
                var lastStock = dates.Values.Max(row => row.LastCapturedStockDate);
                var firstPurchase = dates.Values.Min(row => row.FirstNewPackUseDate);
                if (lastStock is { } stockDate)
                    answer.Add(SupplyDate("The last planned application using captured stock is {0} ({1}).", stockDate,
                        dates.Where(row => row.Value.LastCapturedStockDate == stockDate).Select(row => row.Key)));
                if (firstPurchase is { } purchaseDate)
                    answer.Add(SupplyDate("The first planned application using new packs is {0} ({1}).", purchaseDate,
                        dates.Where(row => row.Value.FirstNewPackUseDate == purchaseDate).Select(row => row.Key)));
            }
            if (supplies.Length > 0 && proposed.Lines.All(line => line.Packs == 0))
                answer.Add(translate("The alternative requires no new packs."));
            if (supplies.Length > 5)
                answer.Add(translate("See the stock and purchases table for the remaining products."));
        }
        var issues = result.Source.IncompleteLines.Select(line => (line.ProductId, PriceUnit: (string?)line.PriceUnit, line.MissingUnitPrice, line.MissingPackSize))
            .Concat(result.Candidates.Select(candidate => (candidate.ProductId, candidate.PriceUnit, candidate.MissingUnitPrice, candidate.MissingPackSize))).ToArray();
        var missingPrices = AddMissing("Captured unit prices are missing for {0}.", issues.Where(issue => issue.MissingUnitPrice)
            .Select(issue => (issue.ProductId, issue.PriceUnit)));
        var missingPacks = AddMissing("Captured pack sizes are missing for {0}.", issues.Where(issue => issue.MissingPackSize)
            .Select(issue => (issue.ProductId, issue.PriceUnit)));
        if (missingPrices || missingPacks)
            answer.Add(translate("See the comparison tables for the remaining products."));
        return string.Join(' ', answer);

        string SupplyAmount(string message, decimal amount, string unit)
            => string.Format(CultureInfo.CurrentCulture, translate(message), amount.ToString("0.######"), unit);

        string SupplyDate(string message, DateOnly date, IEnumerable<Guid> products)
            => string.Format(CultureInfo.CurrentCulture, translate(message), date.ToString("d", CultureInfo.CurrentCulture),
                string.Join(", ", products.Select(ProductName).OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)));

        string ProductName(Guid id) => comparison.ProductNames.GetValueOrDefault(id) ?? translate("Unknown");

        bool AddMissing(string message, IEnumerable<(Guid ProductId, string? PriceUnit)> inputs)
        {
            var products = inputs.DistinctBy(input => input.ProductId).Select(input =>
            {
                var name = ProductName(input.ProductId);
                return KnownUnit(input.PriceUnit) is { } unit ? $"{name} ({unit})" : name;
            }).OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase).Take(6).ToArray();
            if (products.Length > 0)
                answer.Add(string.Format(CultureInfo.CurrentCulture, translate(message), string.Join(", ", products.Take(5))));
            return products.Length > 5;
        }
    }
}
