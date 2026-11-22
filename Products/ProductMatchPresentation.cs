using System.Text.RegularExpressions;
using static AmsRecords.Products.ProductsDtos;

namespace AmsRecords.Products;

public static class ProductMatchPresentation
{
    const RegexOptions CommandOptions = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    public sealed record Choice(ProductWebsiteImportMatchDto Match, string Context)
    {
        public string Label => Join(Match.Name, Context);
    }

    public static IReadOnlyList<Choice> Describe(IEnumerable<ProductWebsiteImportMatchDto> matches, string inactiveLabel)
    {
        var choices = matches.Where(match => match.ProductPubId != Guid.Empty && !string.IsNullOrWhiteSpace(match.Name))
            .DistinctBy(match => match.ProductPubId).Take(10)
            .Select(match => new Choice(match, Context(match, inactiveLabel))).ToArray();
        var duplicates = choices.GroupBy(choice => choice.Label, StringComparer.CurrentCultureIgnoreCase)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        return choices.Select((choice, index) => duplicates.Contains(choice.Label)
            ? choice with { Context = Join(choice.Context, (index + 1).ToString()) } : choice).ToArray();
    }

    public static bool TrySelect(string question, IReadOnlyList<Choice> choices, out Choice? selection)
    {
        selection = null;
        if (choices.Count == 0) return false;
        var text = question.Trim().TrimEnd('.', '!', '?').TrimEnd();
        var command = Regex.Match(text,
            @"\A(?:(?:please\s+)?(?:open|show(?:\s+me)?)|(?:bitte\s+)?(?:öffne|zeige(?:\s+mir)?))\s+(?<target>[^\r\n]+)\z", CommandOptions);
        if (!command.Success) return false;
        var target = command.Groups["target"].Value;
        var position = Regex.Match(target,
            @"\A(?:(?:the\s+|den\s+)?(?<index>first|second|third|ersten|zweiten|dritten|[1-9]|10)\s+(?:product\s+)?(?:match|treffer)|(?:product\s+)?(?:match|treffer)\s+(?:number\s+|nummer\s+)?(?<index>[1-9]|10))\z",
            CommandOptions);
        if (position.Success)
        {
            var index = position.Groups["index"].Value.ToLowerInvariant() switch
            {
                "first" or "ersten" => 1,
                "second" or "zweiten" => 2,
                "third" or "dritten" => 3,
                var number => int.Parse(number, System.Globalization.CultureInfo.InvariantCulture)
            };
            selection = choices.ElementAtOrDefault(index - 1);
            return true;
        }
        if (Regex.IsMatch(target, @"\A(?:(?:the\s+)?(?:product\s+)?match|that\s+product|(?:den\s+)?treffer|dieses\s+produkt)\z", CommandOptions))
        {
            selection = choices.Count == 1 ? choices[0] : null;
            return true;
        }
        string Normalize(string value) => Regex.Replace(value.Trim().Trim('"', '“', '”', '„').Trim().Normalize(), @"\s+", " ");
        var name = Normalize(target);
        var unlabelled = Normalize(Regex.Replace(target,
            @"\A(?:(?:the\s+)?(?:product(?:\s+match)?|match)|(?:das\s+)?produkt|(?:den\s+)?treffer)\s+", "", CommandOptions));
        var matching = choices.Where(choice => new[] { choice.Match.Name, choice.Label }.Any(label =>
            string.Equals(Normalize(label), name, StringComparison.OrdinalIgnoreCase)
            || string.Equals(Normalize(label), unlabelled, StringComparison.OrdinalIgnoreCase))).Take(2).ToArray();
        selection = matching is [var exact] ? exact : null;
        return matching.Length > 0;
    }

    static string Context(ProductWebsiteImportMatchDto match, string inactiveLabel)
    {
        if (match.Catalogue is not { } catalogue) return match.ScopeLabel ?? "";
        var scope = string.Equals(match.ScopeLabel, catalogue.CompanyName, StringComparison.CurrentCultureIgnoreCase)
            ? null : match.ScopeLabel;
        var pack = catalogue.Pack > 0 && !string.IsNullOrWhiteSpace(catalogue.PackUnit)
            ? $"{catalogue.Pack:0.######} {catalogue.PackUnit}" : null;
        return Join(catalogue.CompanyName, scope, pack, catalogue.Active ? null : inactiveLabel);
    }

    static string Join(params string?[] parts) => string.Join(" · ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
}
