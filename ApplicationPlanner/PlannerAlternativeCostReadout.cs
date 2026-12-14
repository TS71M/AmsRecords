using System.Globalization;
using Lib.Planning;

namespace AmsRecords.ApplicationPlanner;

public static class PlannerAlternativeCostReadout
{
    public const string PreviewRequired = "Preview the stock-first alternative to see its cost comparison.";
    public const string StockBalancePreviewRequired = "Preview the stock-first alternative to compare remaining captured stock.";
    public const string PurchaseDriversPreviewRequired = "Preview the stock-first alternative to explain the purchase cost difference.";
    public const string PurchaseListPreviewRequired = "Preview the stock-first alternative to see which new packs it requires.";
    public const string MissingCostInputsPreviewRequired = "Preview the stock-first alternative to check for missing prices or pack sizes.";
    public const string ProductSupplyPreviewRequired = "Preview the stock-first alternative to compare stock and purchases for a product.";
    public const string ProductSupplyNotFound = "That product is unavailable in the original and alternative programme comparison.";

    public static IReadOnlyDictionary<string, string> DescribeProductSupply(PlannerNitrogenAlternativeCostDto comparison,
        Func<string, string> translate)
    {
        var original = comparison.Result.Source.Lines.ToDictionary(line => line.ProductId);
        var alternative = comparison.Result.Proposed?.Lines.ToDictionary(line => line.ProductId);
        return comparison.ProductNames.Where(entry => !string.IsNullOrWhiteSpace(entry.Value))
            .GroupBy(entry => PlanningProductNames.Key(entry.Value)).Where(group => group.Any(entry =>
                original.ContainsKey(entry.Key) || alternative?.ContainsKey(entry.Key) == true))
            .ToDictionary(group => group.Key, group => group.Take(2).ToArray() is [var product]
                ? Describe(product.Key, product.Value)
                : translate("More than one product in this comparison has that name. Check the stock and purchases table for each variant."));

        string Describe(Guid id, string name)
        {
            var before = original.GetValueOrDefault(id);
            var after = alternative?.GetValueOrDefault(id);
            var unit = KnownUnit(after?.PriceUnit ?? before?.PriceUnit);
            // A present line with zero required quantity represents an unavailable
            // supply calculation. A missing line in a calculated programme means no use.
            if (unit is null || before is { RequiredQuantity: <= 0 } || after is { RequiredQuantity: <= 0 })
                return translate("Stock and purchase quantities could not be calculated for that product.");

            var originalLabel = translate("Original");
            var alternativeLabel = translate("Alternative");
            var lines = new List<string> { name, Supply(originalLabel, before) };
            if (alternative is null && before is not null)
            {
                lines.Add(string.Format(CultureInfo.CurrentCulture, translate("Original planned product quantity is {0} {1}."),
                    Amount(before.RequiredQuantity), unit));
                if (before.PurchaseCost is { } originalCost)
                    lines.Add($"{translate("Estimated new-pack purchases")} · {originalCost:N2}");
                lines.Add(translate("The preview has no calculated alternative for comparison."));
                return string.Join('\n', lines);
            }

            lines.Add(Supply(alternativeLabel, after));
            lines.Add(string.Format(CultureInfo.CurrentCulture, translate("Planned product quantity. Original {0} {2}, alternative {1} {2}."),
                Amount(before?.RequiredQuantity ?? 0m), Amount(after?.RequiredQuantity ?? 0m), unit));
            var beforeCost = before is null ? 0m : before.PurchaseCost;
            var afterCost = after is null ? 0m : after.PurchaseCost;
            if (beforeCost.HasValue && afterCost.HasValue)
                lines.Add(Compare("Estimated new-pack purchases", beforeCost, afterCost, beforeCost - afterCost, translate));
            else
                lines.Add(translate("The purchase cost difference is unavailable until both programmes can be priced."));
            if (comparison.StockBalances?.GetValueOrDefault(id) is { } balance)
                lines.Add(string.Format(CultureInfo.CurrentCulture, translate("Captured stock left. Original {0} {2}, alternative {1} {2}."),
                    Amount(balance.OriginalRemaining), Amount(balance.AlternativeRemaining), balance.Unit));
            if (after is { Packs: > 0 } && comparison.SupplyDates?.GetValueOrDefault(id)?.FirstNewPackUseDate is { } firstPurchase)
                lines.Add(string.Format(CultureInfo.CurrentCulture, translate("First planned new-pack use {0:d}"), FormatAssistantDate(firstPurchase)) + ".");
            return string.Join('\n', lines);

            string Supply(string label, StockFirstNitrogenCostSearch.CostLine? line)
            {
                var packs = line is null ? "0" : line.Packs?.ToString("0", CultureInfo.CurrentCulture) ?? translate("Unknown");
                var summary = string.Format(CultureInfo.CurrentCulture, translate("{0}. Captured stock used {1} {2}. New packs required {3}."),
                    label, Amount(line?.StockUsed ?? 0m), unit, packs);
                if (line is { Packs: > 0, PackSize: > 0 and var size })
                    summary += " " + string.Format(CultureInfo.CurrentCulture, translate("Each pack contains {0} {1}."), Amount(size), unit);
                if (line?.CommittedPackUsed is > 0 and var committed)
                    summary += " " + string.Format(CultureInfo.CurrentCulture, translate("Packs already planned for unchanged work cover {0} {1}."),
                        Amount(committed), unit);
                if (line is not null && MissingInputLabel(line.MissingUnitPrice, line.MissingPackSize, unit, translate) is { } missing)
                    summary += " " + missing;
                return summary;
            }
        }

        static string Amount(decimal value) => value.ToString("0.######", CultureInfo.CurrentCulture);
    }

    public static string FormatPurchaseList(PlannerNitrogenAlternativeCostDto comparison, Func<string, string> translate)
    {
        if (comparison.Result.Proposed is not { } proposal || proposal.Lines.Any(line => line.Packs is null))
            return translate("The new-pack requirements for this alternative are unavailable.");

        var purchases = proposal.Lines.Where(line => line.Packs > 0).Select(line => (
            Name: comparison.ProductNames.GetValueOrDefault(line.ProductId) ?? translate("Unknown"),
            Packs: line.Packs!.Value,
            line.PackSize,
            Unit: KnownUnit(line.PriceUnit),
            FirstUse: comparison.SupplyDates?.GetValueOrDefault(line.ProductId)?.FirstNewPackUseDate))
            .OrderBy(product => product.FirstUse ?? DateOnly.MaxValue)
            .ThenBy(product => product.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        if (purchases.Length == 0) return translate("The alternative requires no new packs.");

        var totalPacks = purchases.Sum(product => product.Packs);
        var answer = new List<string>
        {
            string.Format(CultureInfo.CurrentCulture, translate(totalPacks == 1 ? "The alternative is estimated to require {0} new pack in total."
                : "The alternative is estimated to require {0} new packs in total."), totalPacks.ToString("0"))
        };
        foreach (var product in purchases)
        {
            var line = string.Format(CultureInfo.CurrentCulture, translate(product.Packs == 1
                ? "The alternative requires {0} new pack of {1}." : "The alternative requires {0} new packs of {1}."),
                product.Packs.ToString("0"), product.Name);
            if (product.PackSize is > 0 and var size && product.Unit is { } unit)
                line += " " + string.Format(CultureInfo.CurrentCulture, translate("Each pack contains {0} {1}."),
                    size.ToString("G29", CultureInfo.CurrentCulture), unit);
            if (product.FirstUse is { } date)
                line += " " + string.Format(CultureInfo.CurrentCulture, translate("First planned new-pack use {0:d}"), FormatAssistantDate(date)) + ".";
            answer.Add(line);
        }
        return string.Join('\n', answer);
    }

    public static string FormatPurchaseDrivers(PlannerNitrogenAlternativeCostDto comparison, Func<string, string> translate)
    {
        var result = comparison.Result;
        if (result.Proposed is not { } proposed || result.Source.PurchaseCost is null || proposed.PurchaseCost is null
            || result.Source.Lines.Concat(proposed.Lines).Any(line => line.PurchaseCost is null))
            return translate("The purchase cost difference is unavailable until both programmes can be priced.");

        var originalCosts = CostsByProduct(result.Source);
        var alternativeCosts = CostsByProduct(proposed);
        var changes = originalCosts.Keys.Union(alternativeCosts.Keys).Select(product =>
            (Name: comparison.ProductNames.GetValueOrDefault(product) ?? translate("Unknown"),
                Original: originalCosts.GetValueOrDefault(product), Alternative: alternativeCosts.GetValueOrDefault(product)))
            .Where(product => product.Original != product.Alternative)
            .OrderByDescending(product => Math.Abs(product.Original - product.Alternative))
            .ThenBy(product => product.Name, StringComparer.CurrentCultureIgnoreCase).Take(6).ToArray();

        var answer = new List<string>
        {
            Compare("Estimated new-pack purchases", result.Source.PurchaseCost, proposed.PurchaseCost, result.PurchaseSavings, translate),
            Compare("Material value consumed", result.Source.MaterialCost, proposed.MaterialCost, result.MaterialSavings, translate),
            translate("Estimates use captured prices and stock. Unchanged planned demand is taken into account.")
        };
        if (changes.Length == 0)
            answer.Add(translate("The estimated purchase cost is unchanged for each product."));
        else
        {
            answer.Add(translate("These products account for the largest changes in estimated new-pack purchases."));
            foreach (var product in changes.Take(5))
                answer.Add(string.Format(CultureInfo.CurrentCulture,
                    translate("{0}. Original {1}, alternative {2}."),
                    product.Name, product.Original.ToString("0.00######"), product.Alternative.ToString("0.00######")));
        }
        var originalHasMore = AddSupply(answer, comparison, result.Source, translate, alternative: false);
        var alternativeHasMore = AddSupply(answer, comparison, proposed, translate, alternative: true);
        if (changes.Length > 5 || originalHasMore || alternativeHasMore)
            answer.Add(translate("See the stock and purchases table for the remaining products."));
        return string.Join('\n', answer);

        static Dictionary<Guid, decimal> CostsByProduct(StockFirstNitrogenCostSearch.Estimate estimate)
            => estimate.Lines.GroupBy(line => line.ProductId).ToDictionary(group => group.Key,
                group => group.Sum(line => line.PurchaseCost!.Value));
    }

    static string Compare(string label, decimal? original, decimal? alternative, decimal? saving, Func<string, string> translate)
    {
        string Amount(decimal? value) => value?.ToString("N2") ?? translate("Unknown");
        return string.Format(CultureInfo.CurrentCulture, translate(saving is < 0
                ? "{0}. Original {1}, alternative {2}, increase {3}."
                : "{0}. Original {1}, alternative {2}, saving {3}."),
            translate(label), Amount(original), Amount(alternative), Amount(saving is < 0 ? -saving : saving));
    }

    public static string FormatStockBalance(PlannerNitrogenAlternativeCostDto comparison, Func<string, string> translate)
    {
        if (comparison.StockBalances is not { } balances)
            return translate("Remaining captured stock is unavailable for this comparison.");
        if (balances.Count == 0)
            return translate("Neither programme uses a product with captured stock.");
        var rows = balances.Select(pair => (Name: comparison.ProductNames.GetValueOrDefault(pair.Key) ?? translate("Unknown"), pair.Value))
            .OrderBy(product => product.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        return string.Join('\n', new[] { translate("Estimated captured stock left after unchanged planned work and each programme.") }
            .Concat(rows.Select(product => string.Format(CultureInfo.CurrentCulture,
                translate("{0}. Original {1} {3}, alternative {2} {3}."), product.Name,
                product.Value.OriginalRemaining.ToString("0.######"), product.Value.AlternativeRemaining.ToString("0.######"), product.Value.Unit))));
    }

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
        var price = missingUnitPrice
            ? KnownUnit(unit) is { } priceUnit
                ? string.Format(CultureInfo.CurrentCulture, translate("Captured unit price per {0} is missing."), priceUnit)
                : translate("Captured unit price is missing.")
            : null;
        if (!missingPackSize) return price;
        var pack = translate("Captured pack size is missing.");
        return price is null ? pack : $"{price} {pack}";
    }

    static string? KnownUnit(string? unit)
        => ApplicationProductCostCalculator.SameDimensionPackUnitFactor(unit, unit).HasValue ? unit?.Trim() : null;

    static string FormatAssistantDate(DateOnly date)
    {
        var culture = CultureInfo.CurrentCulture;
        var format = culture.TwoLetterISOLanguageName switch
        {
            "en" or "fr" or "iv" => "d MMMM yyyy",
            "de" => "d. MMMM yyyy",
            "es" or "pt" => "d 'de' MMMM 'de' yyyy",
            _ => "d"
        };
        return date.ToString(format, culture);
    }

    public static string FormatMissingCostInputs(PlannerNitrogenAlternativeCostDto comparison, Func<string, string> translate)
    {
        var lines = MissingCostInputLines(comparison, translate).ToArray();
        return lines.Length > 0 ? string.Join('\n', lines)
            : translate("This comparison identifies no missing captured price or pack size.");
    }

    static IEnumerable<string> MissingCostInputLines(PlannerNitrogenAlternativeCostDto comparison, Func<string, string> translate)
    {
        var result = comparison.Result;
        var issues = result.Source.IncompleteLines.Select(line => (line.ProductId, PriceUnit: (string?)line.PriceUnit, line.MissingUnitPrice, line.MissingPackSize))
            .Concat(result.Candidates.Select(candidate => (candidate.ProductId, candidate.PriceUnit, candidate.MissingUnitPrice, candidate.MissingPackSize))).ToArray();
        var prices = Products(issues.Where(issue => issue.MissingUnitPrice).Select(issue => (issue.ProductId, issue.PriceUnit)));
        var packs = Products(issues.Where(issue => issue.MissingPackSize).Select(issue => (issue.ProductId, issue.PriceUnit)));
        if (prices.Length > 0)
            yield return Format("Captured unit prices are missing for {0}.", prices);
        if (packs.Length > 0)
            yield return Format("Captured pack sizes are missing for {0}.", packs);
        if (prices.Length > 5 || packs.Length > 5)
            yield return translate("See the comparison tables for the remaining products.");

        string Format(string message, string[] products)
            => string.Format(CultureInfo.CurrentCulture, translate(message), string.Join(", ", products.Take(5)));

        string[] Products(IEnumerable<(Guid ProductId, string? PriceUnit)> inputs)
            => inputs.DistinctBy(input => input.ProductId).Select(input =>
            {
                var name = comparison.ProductNames.GetValueOrDefault(input.ProductId) ?? translate("Unknown");
                return KnownUnit(input.PriceUnit) is { } unit ? $"{name} ({unit})" : name;
            }).OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase).Take(6).ToArray();
    }

    public static string Format(PlannerNitrogenAlternativeCostDto comparison, Func<string, string> translate,
        PlannerNitrogenAlternativeOptionsDto? options = null)
    {
        var result = comparison.Result;

        var answer = new List<string>
        {
            translate(StatusLabel(result.Status)).TrimEnd('.') + ".",
            translate("Estimates use captured prices and stock. Unchanged planned demand is taken into account."),
            Compare("Estimated new-pack purchases", result.Source.PurchaseCost, result.Proposed?.PurchaseCost, result.PurchaseSavings, translate),
            Compare("Material value consumed", result.Source.MaterialCost, result.Proposed?.MaterialCost, result.MaterialSavings, translate)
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
                    options.IntervalDays, options.CutoffPercent.ToString("0.############################")));
            }
        }
        var originalHasMore = AddSupply(answer, comparison, result.Source, translate, alternative: false);
        var alternativeHasMore = false;
        if (result.Proposed is { } proposed)
        {
            alternativeHasMore = AddSupply(answer, comparison, proposed, translate, alternative: true);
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
        }
        if (originalHasMore || alternativeHasMore)
            answer.Add(translate("See the stock and purchases table for the remaining products."));
        answer.AddRange(MissingCostInputLines(comparison, translate));
        return string.Join(' ', answer);

        string SupplyDate(string message, DateOnly date, IEnumerable<Guid> products)
            => string.Format(CultureInfo.CurrentCulture, translate(message), FormatAssistantDate(date),
                string.Join(", ", products.Select(id => ProductName(comparison, id, translate)).OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)));
    }

    static bool AddSupply(List<string> answer, PlannerNitrogenAlternativeCostDto comparison,
        StockFirstNitrogenCostSearch.Estimate estimate, Func<string, string> translate, bool alternative)
    {
        var supplies = estimate.Lines.Where(line => line.MaterialCost.HasValue && line.RequiredQuantity > 0)
            .OrderBy(line => ProductName(comparison, line.ProductId, translate), StringComparer.CurrentCultureIgnoreCase).Take(6).ToArray();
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
            var product = ProductName(comparison, line.ProductId, translate);
            if (sources.Count > 0)
                answer.Add(string.Format(CultureInfo.CurrentCulture, translate(alternative
                    ? "For {0}, the alternative uses {1}." : "For {0}, the original programme uses {1}."), product, string.Join(", ", sources)));
            if (line.Packs is > 0 and var packs)
            {
                var message = (alternative, packs == 1) switch
                {
                    (true, true) => "The alternative requires {0} new pack of {1}.",
                    (true, false) => "The alternative requires {0} new packs of {1}.",
                    (false, true) => "The original programme requires {0} new pack of {1}.",
                    _ => "The original programme requires {0} new packs of {1}."
                };
                answer.Add(string.Format(CultureInfo.CurrentCulture, translate(message), packs, product));
            }
        }
        if (supplies.Length > 0 && estimate.Lines.All(line => line.Packs == 0))
            answer.Add(translate(alternative ? "The alternative requires no new packs." : "The original programme requires no new packs."));
        return supplies.Length > 5;

        string SupplyAmount(string message, decimal amount, string unit)
            => string.Format(CultureInfo.CurrentCulture, translate(message), amount.ToString("0.######"), unit);

    }

    static string ProductName(PlannerNitrogenAlternativeCostDto comparison, Guid id, Func<string, string> translate)
        => comparison.ProductNames.GetValueOrDefault(id) ?? translate("Unknown");
}
