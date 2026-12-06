using System.Text.RegularExpressions;
using System.Globalization;
using static AmsRecords.Products.ProductsDtos;

namespace AmsRecords.Products;

public enum ProductListRowStatus { NeedsReview, PossibleMatch, Created, Skipped, SaveUnconfirmed, DetailsPending }

public static class ProductListProgress
{
    public const string UnavailableTranscription = "No retained transcription is available for that source row. Open the uploaded image to read it.";
    public const string QuestionPattern = @"^(?:(?:please|bitte)\s+)?(?:how many products (?:are left to review|still need review)|what(?:['’]s| is) left (?:in|on) (?:this|the) product list|wie viele produkte (?:sind noch zu prüfen|muss ich noch prüfen)|was ist in (?:dieser|der) produktliste noch offen)[.!?]?$";
    public const string RecoveryQuestionPattern = @"^(?:(?:please|bitte)\s+)?(?:open (?:the )?next product (?:that needs save recovery|that needs attention after saving)|öffne das nächste produkt zur speicherprüfung)[.!?]?$";
    public const string ReturnQuestionPattern = @"^(?:(?:please|bitte)\s+)?(?:(?:go back|return) to (?:the|this) (?:uploaded )?product list(?: review)?|(?:geh(?:e)? )?zurück zur (?:hochgeladenen )?produktliste)[.!?]?$";

    public static bool AsksForProgress(string question) => Regex.IsMatch(question.Trim(), QuestionPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool AsksForRecovery(string question) => Regex.IsMatch(question.Trim(), RecoveryQuestionPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool AsksToReturn(string question) => Regex.IsMatch(question.Trim(), ReturnQuestionPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static ProductListImportItemDto? FirstRecovery(ProductListImportPreviewDto list, Func<ProductListImportItemDto, ProductListRowStatus> status)
        => list.Items.Where(row => status(row) is ProductListRowStatus.SaveUnconfirmed or ProductListRowStatus.DetailsPending)
            .OrderBy(SourceOrder).FirstOrDefault();

    public static ProductListImportItemDto? FirstPending(ProductListImportPreviewDto list, Func<ProductListImportItemDto, ProductListRowStatus> status)
        => list.Items.Where(row => status(row) == ProductListRowStatus.NeedsReview)
            .OrderBy(SourceOrder).FirstOrDefault();

    static int SourceOrder(ProductListImportItemDto row) => row.SourceRows.Count == 0 ? int.MaxValue : row.SourceRows.Min();

    public static ProductListRowStatus Status(ProductListImportItemDto row, bool skipped, bool savedLocally = false,
        bool detailsPending = false, bool saveUnconfirmed = false)
    {
        if (row.CreatedProductPubId.HasValue || savedLocally)
            return detailsPending ? ProductListRowStatus.DetailsPending : ProductListRowStatus.Created;
        if (saveUnconfirmed) return ProductListRowStatus.SaveUnconfirmed;
        if (skipped) return ProductListRowStatus.Skipped;
        return row.Preview.ExistingMatches?.Count > 0 ? ProductListRowStatus.PossibleMatch : ProductListRowStatus.NeedsReview;
    }

    public static string Describe(ProductListImportPreviewDto list, Func<ProductListImportItemDto, ProductListRowStatus> status,
        Func<ProductListRowStatus, string> label)
    {
        var counts = list.Items.GroupBy(status).ToDictionary(group => group.Key, group => group.Count());
        var rows = Enum.GetValues<ProductListRowStatus>()
            .Where(state => state == ProductListRowStatus.NeedsReview || counts.ContainsKey(state))
            .Select(state => $"{counts.GetValueOrDefault(state)} · {label(state)}");
        return string.Join("\n", rows.Prepend(list.IbuName));
    }

    public sealed record SourceTranscription(IReadOnlyList<string> Aliases, string Text);

    public static IEnumerable<SourceTranscription> DescribeSourceRows(ProductListImportItemDto item, Func<string, string> translate)
    {
        foreach (var number in item.SourceRows.Distinct())
            if (DescribeSourceTranscription(item, number, translate) is { } text)
                yield return new(ProductListQueueCommand.SourceRowAliases(number).ToArray(), text);
    }

    public static string? DescribeSourceTranscription(ProductListImportItemDto item, int row, Func<string, string> translate)
    {
        if (row is < 1 or > 100 || !item.SourceRows.Contains(row)) return null;
        var reading = item.SourceReadings?.GetValueOrDefault(row);
        if (reading is null && item.SourceReadings is null)
        {
            var prefix = FormattableString.Invariant($"Source row {row}: ");
            var legacy = item.Preview.Notes.Where(note => note.StartsWith(prefix, StringComparison.Ordinal)).Take(2).ToArray();
            if (legacy is [var note] && !item.Preview.Notes.Any(value => value.StartsWith("Product name supplied by the user:", StringComparison.Ordinal)))
                reading = new(note[prefix.Length..], false);
        }
        if (reading is null || string.IsNullOrWhiteSpace(reading.Text) || reading.Text.Length > 1500) return null;
        var heading = string.Format(CultureInfo.CurrentCulture, translate("Retained text for source row {0}."), row);
        var attribution = reading.NameSuppliedByUser ? translate("The product name for this row was supplied by the user.") + "\n" : "";
        return heading + "\n" + attribution + reading.Text;
    }
}
