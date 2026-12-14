using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;
using static AmsRecords.Products.ProductsDtos;

namespace AmsRecords.Products;

public sealed record ProductListQueueCommand(string? Name, bool Skipped, string? SourceRow = null)
{
    public const string OpenSourceRowPattern = @"^(?:(?:please|bitte)\s+)?(?:(?:open|review|show)\s+(?:the\s+)?(?:source\s+)?row|(?:öffne|prüfe|zeige)\s+(?:die\s+)?(?:quellzeile|zeile))\s+(?<row>[0-9]{1,3}|[\p{L}]{1,30}(?:[-\s]+[\p{L}]{1,30}){0,2})(?:\s+(?:in|from)\s+the\s+list|\s+(?:in|aus)\s+der\s+liste)?[.!?]?$";
    const string SpokenIndex = @"(?:[0-9]{1,3}|[\p{L}]{1,30}(?:[-\s]+[\p{L}]{1,30}){0,2})";
    public const string OpenSourceMatchPattern = @"^(?:(?:please|bitte)\s+)?(?:(?:open|review|show)\s+(?:catalogue\s+)?match\s+(?<match>" + SpokenIndex
        + @")\s+for\s+(?:source\s+)?row|(?:öffne|prüfe|zeige)\s+(?:katalog)?treffer\s+(?<germanMatch>" + SpokenIndex
        + @")\s+(?:für|zu)\s+(?:quell)?zeile)\s+(?<row>" + SpokenIndex + @")[.!]?$";
    public const string DescribeSourceMatchesPattern = @"^(?:(?:please|bitte)\s+)?(?:(?:which|what)\s+(?:catalog(?:ue)?\s+)?matches\s+(?:(?:are there|are available)\s+)?for\s+(?:source\s+)?row"
        + @"|welche\s+(?:katalog)?treffer\s+(?:gibt es\s+)?(?:für|zu)\s+(?:quell)?zeile)\s+(?<row>[0-9]{1,3}|"
        + AssistantSpokenNumbers.CardinalPhrasePattern + @")[.!?]?$";
    public const string OpenMatchReplyPattern = @"^(?:(?:please|bitte)\s+)?(?:(?:open|review|show)\s+(?:catalog(?:ue)?\s+)?match|(?:öffne|prüfe|zeige)\s+(?:katalog)?treffer)\s+(?<match>[0-9]{1,3}|"
        + AssistantSpokenNumbers.CardinalPhrasePattern + @")[.!]?$";
    public const string DescribeSourceTranscriptionPattern = @"^(?:(?:please|bitte)\s+)?(?:(?:read (?:me )?|what does )source row (?<row>[0-9]{1,3}|"
        + AssistantSpokenNumbers.CardinalPhrasePattern + @")(?: say)?|(?:lies (?:mir )?(?:die )?quellzeile|was steht in (?:der )?quellzeile) (?<germanRow>[0-9]{1,3}|"
        + AssistantSpokenNumbers.CardinalPhrasePattern + @"))(?: vor)?[.!?]?$";
    const string QueueRowNumber = @"(?<row>[0-9]{1,3}|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    static readonly Regex QueueSourceRow = new(@"\A(?:(?:please|bitte)\s+)?(?:(?:(?<skip>skip)\s+|restore\s+)(?:the\s+)?source\s+row\s+"
        + QueueRowNumber + @"(?:\s+(?:in|to)\s+the\s+list)?|(?<skip>überspringe)\s+(?:die\s+)?quellzeile\s+"
        + QueueRowNumber + @"(?:\s+in\s+der\s+liste)?|stelle\s+(?:die\s+)?quellzeile\s+"
        + QueueRowNumber + @"(?:\s+in\s+der\s+liste)?\s+wieder\s+her)[.!]?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string? ReadSourceMatchesQuestion(string question) => ReadSourceRow(question, DescribeSourceMatchesPattern);
    public static string? ReadSourceTranscriptionQuestion(string question) => ReadSourceRow(question, DescribeSourceTranscriptionPattern)
        ?? ReadNumber(question, DescribeSourceTranscriptionPattern, "germanRow");
    public static string? ReadMatchReply(string question) => ReadNumber(question, OpenMatchReplyPattern, "match");
    public static int ReadMatchPosition(string number)
        => Enumerable.Range(1, 10).FirstOrDefault(index => SourceRowAliases(index).Contains(number, StringComparer.OrdinalIgnoreCase));

    public static (string SourceRow, string Match)? ReadSourceMatchRequest(string question)
    {
        if (question.Length > 200 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(question.Trim(), OpenSourceMatchPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var index = match.Groups["match"].Success ? match.Groups["match"] : match.Groups["germanMatch"];
        return (Regex.Replace(match.Groups["row"].Value, @"\s+", " "), Regex.Replace(index.Value, @"\s+", " "));
    }

    public static string? ReadSourceRowRequest(string question) => ReadSourceRow(question, OpenSourceRowPattern);

    static string? ReadSourceRow(string question, string pattern) => ReadNumber(question, pattern, "row");

    static string? ReadNumber(string question, string pattern, string group)
    {
        if (question.Length > 200 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Regex.Match(question.Trim(), pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success && match.Groups[group].Success ? Regex.Replace(match.Groups[group].Value, @"\s+", " ") : null;
    }

    public static IEnumerable<string> SourceRowAliases(int number)
    {
        if (number is < 1 or > 100) yield break;
        yield return number.ToString(CultureInfo.InvariantCulture);
        if (AssistantSpokenNumbers.CardinalSpellings(number) is { } words)
            foreach (var word in words.Split('|')) yield return word;
    }

    public static ProductListImportItemDto? FindUniqueSourceRow(ProductListImportPreviewDto list, string rowNumber)
    {
        var matches = list.Items.Where(row => row.SourceRows.SelectMany(SourceRowAliases)
            .Contains(rowNumber, StringComparer.OrdinalIgnoreCase)).Take(2).ToArray();
        return matches is [var row] ? row : null;
    }

    public static ProductListQueueCommand? Parse(string question)
    {
        if (question.Length > 4000) return null;
        if (question.Length <= 200 && question.IndexOfAny(['\r', '\n']) < 0 && QueueSourceRow.Match(question.Trim()) is { Success: true } source)
            return new(null, source.Groups["skip"].Success, Regex.Replace(source.Groups["row"].Value, @"\s+", " "));
        var match = Regex.Match(question,
            """
            ^\s*(?:(?:please|bitte|por\s+favor|s’il\s+vous\s+plaît|s'il\s+vous\s+plaît)\s+)?
            (?:
                (?:(?<skip>skip|überspringe|omite|ignore|ignora)|restore|restaura|rétablis)\s+
                (?<name>.+?)\s+(?:(?:in|to)\s+the\s+list|in\s+der\s+liste|en\s+la\s+lista|dans\s+la\s+liste|na\s+lista)
                | stelle\s+(?<name>.+?)\s+in\s+der\s+liste\s+wieder\s+her
            )\s*[.!?]?\s*$
            """,
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.IgnorePatternWhitespace);
        var name = match.Groups["name"].Value.Trim().Trim('"', '\'', '„', '“', '”', '«', '»').Trim();
        return match.Success && name.Length > 0 ? new(name, match.Groups["skip"].Success) : null;
    }

    public ProductListImportItemDto? FindTarget(ProductListImportPreviewDto list)
        => SourceRow is { } source ? FindUniqueSourceRow(list, source)
            : Name is { } name ? FindUniqueRow(list, name) : null;

    public static ProductListImportItemDto? FindUniqueRow(ProductListImportPreviewDto list, string name)
    {
        var matches = list.Items.Where(row => string.Equals(row.Preview.Name?.Trim(), name, StringComparison.OrdinalIgnoreCase)
            || string.Equals(row.CreatedName?.Trim(), name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
        return matches is [var row] ? row : null;
    }
}
