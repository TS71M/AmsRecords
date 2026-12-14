using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;
using AmsRecords.Products;
using Lib.Enums;
using Lib.Planning;
using Lib.Utilities;

namespace AmsRecords.Assistant;

public static class AssistantProductCreationCommand
{
    const string NonPackagingField = @"account(?:[ \t]+number)?|konto(?:nummer)?|cuenta|compte|conta|rate unit|mengeneinheit|unidad de dosis|unité de dose|unidade da dose|area unit|flächeneinheit|unidad de superficie|unité de surface|unidade de área";
    const string PackagingField = @"pack unit|packaging unit|gebindeeinheit|packungseinheit|unidad del envase|unité de conditionnement|unidade da embalagem|pack size|package size|gebindegröße|packungsgröße|tamaño del envase|taille du conditionnement|tamanho da embalagem";
    const string Field = NonPackagingField + "|" + PackagingField;
    const RegexOptions Compare = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    public const string SpokenPackNumberPattern = "(?:" + AssistantSpokenNumbers.DecimalPhrasePattern + "|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    const string PackQuantityPattern = SpokenPackNumberPattern + @"|\d{1,12}(?:[.,]\d{1,6})?";
    const string NamedPackage = @"(?:(?:please|bitte)[ \t]+)?(?:use|choose|take|verwende|wähle|nimm)[ \t]+(?:the[ \t]+|d(?:as|en|ie)[ \t]+)?"
        + "(?<quantity>" + PackQuantityPattern + @")[- \t]+(?<unit>[\p{L}][\p{L}³ .-]{0,79}?)[- \t]+"
        + @"(?:pack(?:age)?|bag|bottle|container|sack|beutel|flasche|kanister|gebinde|packung)[.!]?";
    static readonly Regex NamedPackageChoice = new(@"\A" + NamedPackage + @"\z", Compare, TimeSpan.FromMilliseconds(100));
    public const string WholePackPriceUnit = @"(?:pack(?:age)?|bag|bottle|container|sack|beutel|flasche|kanister|gebinde|packung)";
    const string WholePackPriceInstruction =
        "(?:(?:correction|korrektur)\\s*[:,]\\s*)?(?<number>" + SpokenPackNumberPattern + @"|[+-]?[0-9]+(?:[.,][0-9]+)?)"
        + @"[ \t]*(?:(?:per[ \t]+|pro[ \t]+|/[ \t]*)" + WholePackPriceUnit
        + @"|for[ \t]+the[ \t]+(?:whole[ \t]+)?(?:pack(?:age)?|bag|bottle)|für[ \t]+das[ \t]+(?:ganze[ \t]+)?gebinde)[.!]?";
    public static string WholePackPriceBrowserPattern { get; } =
        "^" + Regex.Replace(WholePackPriceInstruction, @"\(\?<\w+>", "(?:") + "$";
    static readonly Regex WholePackPrice = new(@"\A" + WholePackPriceInstruction + @"\z",
        Compare, TimeSpan.FromMilliseconds(100));

    public static (bool Recognized, decimal? Amount) ReadWholePackPrice(string question)
    {
        if (question.Trim() is not { Length: > 0 and <= 80 } text) return default;
        var match = WholePackPrice.Match(text);
        if (!match.Success) return default;
        var number = match.Groups["number"].Value;
        var amount = ReadSpokenPackAmount(number) ?? ReadExactPackPrice(number);
        return (true, amount is decimal value && ProductCataloguePack.IsSupported(value) ? value : null);
    }

    public static decimal? ReadExactPackPrice(string text) => !Regex.IsMatch(text, @"\A[1-9]\d{0,2}[.,]\d{3}\z")
        && decimal.TryParse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount)
        && ProductCataloguePack.IsSupported(amount) ? amount : null;
    public static IReadOnlyList<string> RequiredFields { get; } = Array.AsReadOnly(new[] { "account", "rate unit", "area unit", "pack unit" });
    public const string PhotoResumePattern = @"^(?:(?:resume|continue)\s+(?:(?:this|the|my)\s+)?product(?:\s+label)?\s+(?:setup|review)|(?:Produkteinrichtung|Produktprüfung)\s+fortsetzen)(?:\s*[,:.!]\s*(?<reply>[^\r\n]*))?$";
    public const string LabelCatalogueQuestion = "Which catalogue company should own the new product? Give its permitted name or public ID.";
    public const string NamedLabelCatalogueQuestion = "Which catalogue should I check for this product? Reply with its public company ID.";

    public static bool IsLabelCataloguePrompt(string answer) => answer.EndsWith(LabelCatalogueQuestion, StringComparison.Ordinal)
        || answer.EndsWith(NamedLabelCatalogueQuestion, StringComparison.Ordinal);
    public const string LabelCatalogueReplyPattern = @"^\s*(?:for that product label\s*[,–:]?\s+use catalogue|für dieses produktetikett\s*[,–:]?\s+verwende katalog)\s+(?<company>[^?;\r\n]{1,254})\s*$";

    public static string? ReadLabelCatalogueReply(string question)
    {
        var match = Regex.Match(question, LabelCatalogueReplyPattern, Compare);
        var company = match.Groups["company"].Value.Trim().TrimEnd('.', '!').TrimEnd().Trim('"', '“', '”', '„').Trim();
        return company.Length is > 0 and <= 250 ? company : null;
    }

    public static string? ReadPhotoResumeReply(string instruction)
    {
        if (instruction.Length > 1000) return null;
        var match = Regex.Match(instruction.Trim(), PhotoResumePattern, Compare);
        return match.Success ? match.Groups["reply"].Value.Trim() : null;
    }

    public sealed record Choice(string Field, string Value);

    public static IReadOnlyList<Choice>? Read(string? question)
    {
        if (question?.Trim() is not { Length: > 0 and <= 1000 } text) return null;
        if (Regex.IsMatch(text, @"\A(?:what is missing (?:to save this product|from (?:the|this) product setup)|was fehlt (?:zum speichern dieses produkts|für die produkteinrichtung))\s*[?!.]?\z", Compare))
            return [];
        if (text.Contains('?')) return null;
        if (NamedPackageChoice.Match(text) is { Success: true } package)
            return [new("pack size", package.Groups["quantity"].Value + " " + package.Groups["unit"].Value)];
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
                var name when name.StartsWith("account", StringComparison.Ordinal) => "account",
                "konto" or "kontonummer" or "cuenta" or "compte" or "conta" => "account",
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
        var match = Regex.Match(value, $@"\A(?<quantity>{PackQuantityPattern})\s*(?<unit>[\p{{L}}][\p{{L}}\d³ .-]{{0,79}})\z", Compare);
        if (!match.Success) return null;
        var unit = match.Groups["unit"].Value.Trim();
        if (Regex.IsMatch(unit, $@"\A(?:or|oder|to|bis|and|und|point|komma|{AssistantSpokenNumbers.CardinalPhrasePattern})\b", Compare))
            return null;
        return ReadPackQuantity(match.Groups["quantity"].Value) is { } exact ? (exact, unit) : null;
    }

    public static decimal? ReadPackQuantity(string value)
    {
        var amount = ReadSpokenPackAmount(value) ?? ReadExactPackPrice(value);
        return amount is > 0 and var exact && ProductCataloguePack.IsSupported(exact) ? exact : null;
    }

    public static string PackSetupBrowserPattern { get; } =
        @"^(?:(?:please|bitte)\s+)?(?:(?:use|set|choose|verwende|setze|wähle)\s+(?:(?:the|die)\s+)?)?"
        + "(?:" + PackagingField + @")\b(?!.*(?:[,;]|\b(?:and|und|y|et|e)\b)\s*(?:" + NonPackagingField + @")\b)"
        + "|^" + Regex.Replace(NamedPackage, @"\(\?<\w+>", "(?:") + "$";

    public static decimal? ReadSpokenPackAmount(string literal)
    {
        var normalized = AssistantSpokenNumbers.NormalizeDecimals(literal);
        return normalized != literal && decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out var amount) ? amount : AssistantSpokenNumbers.ReadCardinalPhrase(literal);
    }

    public static string? ReadSpokenAccountNumber(string value)
    {
        if (value.Trim() is not { Length: > 0 and <= 160 } spoken || spoken.IndexOfAny(['\r', '\n']) >= 0) return null;
        if (AssistantSpokenNumbers.ReadDigitSequence(spoken, maximumDigits: 12) is { } digits)
            return digits;
        return Regex.IsMatch(spoken, @"\A" + AssistantSpokenNumbers.CardinalPhrasePattern + @"\z", Compare)
            ? AssistantSpokenNumbers.ReadCardinalPhrase(spoken)?.ToString(CultureInfo.InvariantCulture) : null;
    }

    public static ProductCreationChoiceDto[] Match(Choice request, IEnumerable<ProductCreationChoiceDto> choices)
    {
        static string Key(string text) => string.Join(' ', text.Trim().Replace('²', '2').Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var value = Key(request.Value);
        var spokenAccount = request.Field == "account" ? ReadSpokenAccountNumber(value) : null;
        if ((request.Field is "pack unit" or "rate unit") && AgronomyUnitCatalog.IsUnqualifiedDryCapacityUnit(value))
            return [];
        var options = choices.ToArray();
        var exact = options.Where(choice => {
            var label = Key(choice.Name);
            if (choice.Id.ToString().Equals(value, StringComparison.OrdinalIgnoreCase)) return true;
            var sameLabel = request.Field is "pack unit" or "rate unit"
                ? AgronomyUnitCatalog.UnitLabelsEqual(label, value) : label.Equals(value, StringComparison.OrdinalIgnoreCase);
            if (sameLabel) return true;
            var separator = request.Field == "account" ? label.IndexOf(" - ", StringComparison.Ordinal) : -1;
            if (separator < 0 && request.Field == "account" && label.EndsWith(" -", StringComparison.Ordinal))
                return label[..^2].Equals(value, StringComparison.OrdinalIgnoreCase) || label[..^2] == spokenAccount;
            if (separator <= 0) return false;
            var number = label[..separator];
            var name = label[(separator + 3)..];
            return number.Equals(value, StringComparison.OrdinalIgnoreCase) || number == spokenAccount
                || name.Equals(value, StringComparison.OrdinalIgnoreCase)
                || MatchesAccountNumberAndName(value, number, name);
        }).Take(2).ToArray();
        if (exact.Length > 0 || request.Field == "account") return exact;
        var unit = request.Field == "area unit" ? AgronomyUnitCatalog.Find(value, UnitTypes.Surface)
            : AgronomyUnitCatalog.FindExplicitMass(value) ?? AgronomyUnitCatalog.FindExplicitVolume(value);
        return unit is null ? [] : options.Where(option =>
            AgronomyUnitCatalog.Find(option.Name, unit.Type)?.Id == unit.Id).Take(2).ToArray();
    }

    static bool MatchesAccountNumberAndName(string value, string number, string name)
    {
        if (name.Length == 0 || !value.EndsWith(" " + name, StringComparison.OrdinalIgnoreCase)) return false;
        var prefix = value[..^(name.Length + 1)].TrimEnd().TrimEnd(',', '-', '–', '—').TrimEnd();
        return prefix.Equals(number, StringComparison.OrdinalIgnoreCase) || ReadSpokenAccountNumber(prefix) == number;
    }

    public static bool IsNumberedAccountCaption(string value)
    {
        if (value.Length is 0 or > 160 || value.IndexOfAny(['?', '\r', '\n']) >= 0) return false;
        const string digits = "(?:" + AssistantSpokenNumbers.DigitPattern + ")";
        var match = Regex.Match(value,
            $@"\A(?<number>[0-9]{{2,12}}|{digits}(?:[ \t]+{digits}){{1,11}}|{AssistantSpokenNumbers.CardinalPhrasePattern})(?:[ \t]*[,–—-][ \t]*|[ \t]+)\p{{L}}", Compare);
        return match.Success && (Regex.IsMatch(match.Groups["number"].Value, @"\A[0-9]{2,12}\z")
            || ReadSpokenAccountNumber(match.Groups["number"].Value) is { Length: >= 2 });
    }

    public static Choice? ReadFollowUp(string? question, string field, IEnumerable<ProductCreationChoiceDto> options)
    {
        var value = question?.Trim().TrimEnd('.', '!').Trim();
        if (value is not { Length: > 0 and <= 160 } || value.IndexOfAny(['?', '\r', '\n']) >= 0) return null;
        var choice = new Choice(field, value);
        if (Match(choice, options).Length > 0) return choice;
        var spoken = Regex.Replace(value, @"(?:,\s*|\s+)(?:please|bitte)\z", "", Compare);
        return spoken.Length != value.Length && Match(choice with { Value = spoken }, options).Length > 0
            ? choice with { Value = spoken } : null;
    }

    public static Choice? ReadUniqueFollowUp(string question, IEnumerable<(string Field, ProductCreationChoiceDto[] Options)> pending)
    {
        var matches = pending.Select(item => ReadFollowUp(question, item.Field, item.Options)).OfType<Choice>().Take(2).ToArray();
        return matches is [var answer] ? answer : null;
    }

    public static IReadOnlyList<Choice>? ReadFollowUpChoices(string question,
        IEnumerable<(string Field, ProductCreationChoiceDto[] Options)> pending, bool allowUnresolvedAccountChoice = false)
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
                var statedAccount = allowUnresolvedAccountChoice && choice.Field == "account"
                    && (Regex.IsMatch(choice.Value, @"\A[0-9]{1,12}\z", Compare) || ReadSpokenAccountNumber(choice.Value) is not null
                        || IsNumberedAccountCaption(choice.Value));
                if (!options.TryGetValue(choice.Field, out var available) || !statedAccount && Match(choice, available).Length != 1
                    || answers.Any(answer => answer.Field == choice.Field)) return null;
                answers.Add(choice);
            }
        }
        return answers.Count > 0 ? answers : null;
    }
}
