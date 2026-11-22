using System.Globalization;
using System.Text.RegularExpressions;
using AmsRecords.Products;
using Lib.Enums;
using Lib.Utilities;

namespace AmsRecords.Assistant;

public static class AssistantProductCreationCommand
{
    const string Field = @"account|konto|cuenta|compte|conta|rate unit|mengeneinheit|unidad de dosis|unité de dose|unidade da dose|area unit|flächeneinheit|unidad de superficie|unité de surface|unidade de área|pack unit|packaging unit|gebindeeinheit|packungseinheit|unidad del envase|unité de conditionnement|unidade da embalagem|pack size|package size|gebindegröße|packungsgröße|tamaño del envase|taille du conditionnement|tamanho da embalagem";
    const RegexOptions Compare = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    public static IReadOnlyList<string> RequiredFields { get; } = Array.AsReadOnly(new[] { "account", "rate unit", "area unit", "pack unit" });

    public sealed record Choice(string Field, string Value);

    public static IReadOnlyList<Choice>? Read(string? question)
    {
        if (question?.Trim() is not { Length: > 0 and <= 1000 } text) return null;
        if (Regex.IsMatch(text, @"\A(?:what is missing (?:to save this product|from (?:the|this) product setup)|was fehlt (?:zum speichern dieses produkts|für die produkteinrichtung))\s*[?!.]?\z", Compare))
            return [];
        if (text.Contains('?')) return null;
        text = text.TrimEnd('.', '!').TrimEnd();
        if (Regex.IsMatch(text, @"\A(?:(?:please|bitte)\s+)?(?:complete (?:the )?product setup|vervollständige (?:die )?produkteinrichtung)\z", Compare))
            return [];
        text = Regex.Replace(text, @"\A(?:(?:please|bitte)\s+)?(?:use|set|choose|verwende|setze|wähle)\s+(?:the\s+|die\s+)?", "", Compare);
        var choices = new List<Choice>();
        foreach (var part in Regex.Split(text, $@"\s*(?:[,;]|\b(?:and|und|y|et|e)\b)\s*(?=(?:{Field})\b)", Compare))
        {
            var match = Regex.Match(part, $@"\A(?<field>{Field})\b\s*(?:(?:to|auf)\s+|:\s*)?(?<value>.+)\z", Compare);
            if (!match.Success) return null;
            var field = match.Groups["field"].Value.ToLowerInvariant() switch {
                "konto" or "cuenta" or "compte" or "conta" => "account",
                "mengeneinheit" or "unidad de dosis" or "unité de dose" or "unidade da dose" => "rate unit",
                "flächeneinheit" or "unidad de superficie" or "unité de surface" or "unidade de área" => "area unit",
                "packaging unit" or "gebindeeinheit" or "packungseinheit" or "unidad del envase"
                    or "unité de conditionnement" or "unidade da embalagem" => "pack unit",
                "package size" or "gebindegröße" or "packungsgröße" or "tamaño del envase" or "taille du conditionnement"
                    or "tamanho da embalagem" => "pack size",
                var key => key
            };
            var value = match.Groups["value"].Value.Trim().Trim('"', '“', '”', '„');
            if (value.Length is 0 or > 160 || choices.Any(choice => choice.Field == field)) return null;
            choices.Add(new(field, value));
        }
        return choices;
    }

    public static (decimal Quantity, string Unit)? ReadPackSize(string value)
    {
        var match = Regex.Match(value, @"\A(?<quantity>\d{1,12}(?:[.,]\d{1,6})?)\s*(?<unit>[\p{L}][\p{L}\d³ .-]{0,79})\z", Compare);
        var quantity = match.Groups["quantity"].Value;
        return match.Success && !Regex.IsMatch(quantity, @"\A[1-9]\d{0,2}[.,]\d{3}\z")
            && decimal.TryParse(quantity.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var amount) && amount > 0 ? (amount, match.Groups["unit"].Value.Trim()) : null;
    }

    public static ProductCreationChoiceDto[] Match(Choice request, IEnumerable<ProductCreationChoiceDto> choices)
    {
        static string Key(string text) => string.Join(' ', text.Trim().Replace('²', '2').Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var value = Key(request.Value);
        if ((request.Field is "pack unit" or "rate unit") && AgronomyUnitCatalog.IsUnqualifiedDryCapacityUnit(value))
            return [];
        var options = choices.ToArray();
        var exact = options.Where(choice => {
            var label = Key(choice.Name);
            if (choice.Id.ToString().Equals(value, StringComparison.OrdinalIgnoreCase) || label.Equals(value, StringComparison.OrdinalIgnoreCase)) return true;
            var separator = request.Field == "account" ? label.IndexOf(" - ", StringComparison.Ordinal) : -1;
            return separator > 0 && (label[..separator].Equals(value, StringComparison.OrdinalIgnoreCase)
                || label[(separator + 3)..].Equals(value, StringComparison.OrdinalIgnoreCase));
        }).Take(2).ToArray();
        if (exact.Length > 0 || request.Field == "account") return exact;
        var unit = request.Field == "area unit" ? AgronomyUnitCatalog.Find(value, UnitTypes.Surface)
            : AgronomyUnitCatalog.FindExplicitMass(value) ?? AgronomyUnitCatalog.FindExplicitVolume(value);
        return unit is null ? [] : options.Where(option =>
            AgronomyUnitCatalog.Find(option.Name, unit.Type)?.Id == unit.Id).Take(2).ToArray();
    }

    public static Choice? ReadFollowUp(string? question, string field, IEnumerable<ProductCreationChoiceDto> options)
    {
        var value = question?.Trim().TrimEnd('.', '!').Trim();
        if (value is not { Length: > 0 and <= 160 } || value.IndexOfAny(['?', '\r', '\n']) >= 0) return null;
        var choice = new Choice(field, value);
        return Match(choice, options).Length > 0 ? choice : null;
    }

    public static Choice? ReadUniqueFollowUp(string question, IEnumerable<(string Field, ProductCreationChoiceDto[] Options)> pending)
    {
        var matches = pending.Select(item => ReadFollowUp(question, item.Field, item.Options)).OfType<Choice>().Take(2).ToArray();
        return matches is [var answer] ? answer : null;
    }

    public static IReadOnlyList<Choice>? ReadFollowUpChoices(string question,
        IEnumerable<(string Field, ProductCreationChoiceDto[] Options)> pending)
    {
        var options = pending.ToDictionary(item => item.Field, item => item.Options);
        if (ReadUniqueFollowUp(question, options.Select(item => (item.Key, item.Value))) is { } single) return [single];
        if (question.Trim().TrimEnd('.', '!') is not { Length: > 0 and <= 1000 } text || text.IndexOfAny(['?', '\r', '\n']) >= 0) return null;
        text = Regex.Replace(text, @"\A(?:(?:please|bitte)\s+)?(?:use|verwende)\s+", "", Compare);
        var answers = new List<Choice>();
        foreach (var part in Regex.Split(text, @"\s*(?:[,;]|\s+(?:and|und)\s+)\s*", Compare))
        {
            var perArea = Regex.Match(part, @"\A(?<rate>.+?)(?:\s*/\s*|\s+(?:per|pro|je)\s+)(?<area>.+)\z", Compare);
            var pack = Regex.Match(part, @"\A(?<unit>.+?)\s+(?:for (?:the )?(?:pack(?:age|aging)?)|für das Gebinde|je Gebinde)\z", Compare);
            IReadOnlyList<Choice> choices = pack.Success ? [new Choice("pack unit", pack.Groups["unit"].Value)]
                : perArea.Success ? [new Choice("rate unit", perArea.Groups["rate"].Value), new Choice("area unit", perArea.Groups["area"].Value)]
                : Read(part) ?? (ReadUniqueFollowUp(part, options.Select(item => (item.Key, item.Value))) is { } unique ? [unique] : []);
            if (choices.Count == 0) return null;
            foreach (var choice in choices)
            {
                if (!options.TryGetValue(choice.Field, out var available) || Match(choice, available).Length != 1
                    || answers.Any(answer => answer.Field == choice.Field)) return null;
                answers.Add(choice);
            }
        }
        return answers.Count > 0 ? answers : null;
    }
}
