using System.Globalization;
using System.Text.RegularExpressions;
using Lib.Planning;
using Lib.Utilities;
using static AmsRecords.Products.ProductsDtos;

namespace AmsRecords.Products;

public static class ProductMatchPresentation
{
    public const string LabelComparisonPattern =
        @"^(?:(?<english>(?:please\s+)?compare\s+(?:(?<englishReference>it)|(?:(?:the|this)\s+)?(?:attached\s+)?(?:product\s+)?label)\s+(?:with|against|to))"
        + @"|(?:bitte\s+)?vergleiche\s+(?:(?<germanReference>es)|(?:das\s+)?(?:angehängte\s+)?(?:produkt)?etikett)\s+mit)\s+(?<choice>[^\r\n;!?]+?)[.!?]?$";
    public const string LabelComparisonChoicePattern = @"(?:^|\s)(?:match|treffer|option)(?=\s|$)";
    public const string GermanLabelComparisonArticlePattern = @"^dem\s+";
    public const string CompareOpenedLabelEnglish = "Compare the attached label with this one.";
    public const string CompareOpenedLabelGerman = "Vergleiche das angehängte Etikett mit diesem Produkt.";

    public static bool IsOpenedLabelComparison(string question)
        => question.Equals(CompareOpenedLabelEnglish, StringComparison.OrdinalIgnoreCase)
            || question.Equals(CompareOpenedLabelGerman, StringComparison.OrdinalIgnoreCase);

    public readonly record struct LabelComparison(string SelectionText, bool English)
    {
        public string Command => English ? CompareOpenedLabelEnglish : CompareOpenedLabelGerman;

        public Choice? Select(IReadOnlyList<Choice> choices)
            => TrySelect(SelectionText, choices, out var selection)
                || TrySelect((English ? "Open " : "Öffne ") + SelectionText, choices, out selection)
                ? selection : null;
    }

    public static LabelComparison? ReadLabelComparison(string question, bool hasLabelContext = false)
    {
        if (question.Length > 280) return null;
        var match = Regex.Match(question.Trim(), LabelComparisonPattern, CommandOptions);
        if (!match.Success || !hasLabelContext && (match.Groups["englishReference"].Success || match.Groups["germanReference"].Success))
            return null;
        var english = match.Groups["english"].Success;
        var choice = match.Groups["choice"].Value;
        if (!english) choice = Regex.Replace(choice, GermanLabelComparisonArticlePattern, "den ", CommandOptions);
        var catalogueChoice = Regex.Replace(choice, NutrientFirstChoicePattern,
            "${choiceLead}${connector} ${nutrientValue} ${nutrientTerm}", CommandOptions);
        if (!Regex.IsMatch(choice, LabelComparisonChoicePattern, CommandOptions)
            && !Regex.IsMatch(choice, PositionReplyPattern, CommandOptions)
            && !Regex.IsMatch(catalogueChoice, CatalogueChoicePattern, CommandOptions))
            return null;
        return new(choice, english);
    }

    const RegexOptions CommandOptions = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    public const string MatchListQuestionPattern =
        @"^(?:what (?:product |catalogue )?matches did you find|(?:please )?(?:read|list) (?:out )?(?:the )?(?:product |catalogue )?matches"
        + @"|welche (?:produkt|katalog)?treffer hast du gefunden|(?:bitte )?lies (?:die )?(?:produkt|katalog)?treffer vor)[.!?]?$";
    static readonly Regex MatchReadout = new(MatchListQuestionPattern, CommandOptions, TimeSpan.FromMilliseconds(100));

    public static bool AsksForMatchList(string question) => question.Length <= 120 && MatchReadout.IsMatch(question.Trim());

    const string OpenCommand = @"(?:(?:please\s+)?(?:open|show(?:\s+me)?)|(?:bitte\s+)?(?:öffne|zeige(?:\s+mir)?))\s+(?:bitte\s+)?";
    public const string SingleMatchCommandPattern = "^" + OpenCommand
        + @"(?:(?:the\s+)?(?:product\s+)?match|(?:that|this)\s+(?:product|one)|it|(?:den\s+)?treffer|dieses\s+produkt|es)"
        + @"(?:,?\s+(?:please|bitte))?$";
    const string PackAmount = @"[0-9]{1,12}(?:[.,][0-9]{1,6})?";
    const string PackUnit = @"[\p{L}][\p{L}\p{N}. \t-]{0,39}?";
    const string PackHyphen = @"[-\u2010\u2011]";
    const string PackAmountSeparator = @"[ \t]*(?:" + PackHyphen + @"[ \t]*)?";
    const string PackTargetSeparator = @"(?:[ \t]*" + PackHyphen + @"[ \t]*|\s+)";
    const string Container = @"(?:bag|sack|bottle|container|canister|kanister|flasche|beutel)";
    const string Article = @"(?:(?:the|den|das)\s+)?";
    const string MatchTarget = @"(?:product\s+match|match|product|one|treffer|produkt)";
    const string PackTarget = @"(?:product\s+match|match|product|one|pack|treffer|produkt|gebinde)";
    const string PackSizeLabel = @"(?:pack\s+size|packaging\s+size|gebindegröße)";
    const string PackQualifier = @"(?:with\s+(?:(?:a|the)\s+)?|in\s+(?:(?:a|the)\s+)?|mit\s+(?:(?:einem|einer|der|dem)\s+)?|im\s+)";
    const string Barcode = @"(?:barcode|gtin|ean)";
    const string GramsPerLitre = @"(?:g[ \t]*/[ \t]*l|g[ \t]*[·⋅][ \t]*l[ \t]*(?:[-−]1|⁻¹)|grams?[ \t]+per[ \t]+lit(?:re|er)|gramm[ \t]+pro[ \t]+liter)";
    public const string MilligramsPerLitrePattern = @"(?:mg[ \t]*/[ \t]*l|mg[ \t]*(?:[·⋅][ \t]*|[ \t]+)l[ \t]*(?:[-−]1|⁻¹)|milligrams?[ \t]+per[ \t]+lit(?:re|er)|milligramm[ \t]+pro[ \t]+liter)";
    const string GramsPerKilogram = @"(?:g[ \t]*/[ \t]*kg|g[ \t]*(?:[·⋅][ \t]*|[ \t]+)kg[ \t]*(?:[-−]1|⁻¹)|grams?[ \t]+per[ \t]+kilogram(?:me)?|gramm[ \t]+pro[ \t]+kilogramm)";
    const string CatalogueQualifier = @"\s+(?:from|von|aus\s+dem\s+katalog\s+von)\s+(?<company>[^\r\n!?;]{1,160}?)";
    static readonly (string Code, string Names)[] NutrientNames =
    [
        ("N", @"(?:total\s+)?nitrogen|gesamtstickstoff|stickstoff|N"),
        ("P", @"(?:total\s+)?phosphorus|gesamtphosphor|phosphor|P"),
        ("P2O5", @"P[2₂]O[5₅]"),
        ("K", @"(?:total\s+)?potassium|gesamtkalium|kalium|K"),
        ("K2O", @"K[2₂]O|potassium\s+oxide|kaliumoxid"),
        ("S", @"sul(?:f|ph)ur|schwefel|S"),
        ("SO3", @"SO[3₃]|sul(?:f|ph)ur\s+trioxide|schwefeltrioxid"),
        ("CA", @"calcium|kalzium|Ca"),
        ("CAO", @"CaO|calcium\s+oxide|kalziumoxid"),
        ("MG", @"magnesium|Mg"),
        ("MGO", @"MgO|magnesium\s+oxide|magnesiumoxid"),
        .. FertilizerElementEntry.SupportedCodes.Except(["N", "P", "K", "S", "CA", "MG"], StringComparer.Ordinal)
            .Select(code => (code, string.Join('|', FertilizerElementEntry.Names(code).Append(code).Select(Regex.Escape))))
    ];
    static string NamedNutrients(string prefix)
        => string.Join("|", NutrientNames.Select(nutrient => $"(?<{prefix}{nutrient.Code}>{nutrient.Names})"));
    static string NutrientChoice(string prefix, string perLitre, string perKilogram)
        => $"(?<{prefix}Amount>{PackAmount})" + @"[ \t]*(?:%|percent|prozent|"
            + $"(?<{perLitre}>{GramsPerLitre}|(?<{perLitre}Milli>{MilligramsPerLitrePattern}))|(?<{perKilogram}>{GramsPerKilogram}))"
            + @"\s+(?:of\s+)?(?:" + NamedNutrients(prefix) + ")";
    const string CatalogueChoiceLead = "^(?:" + OpenCommand + Article + @"|(?:the|der|den|das)\s+)"
        + @"(?:(?<status>(?:in)?active|(?:in)?aktiv(?:en|e)?)\s+)?";
    const string SameLabelPackQualifier = @"(?<sameLabelPack>with\s+(?:the\s+)?(?:same|matching)\s+(?:pack|packaging)\s+size(?:\s+as\s+(?:on\s+)?the\s+label)?"
        + @"|mit\s+(?:(?:der|einer)\s+)?(?:gleichen|passenden)\s+gebindegröße(?:\s+wie\s+auf\s+dem\s+etikett)?)";
    const string SameLabelPhotoQualifier = @"(?<sameLabelPhoto>with\s+(?:the\s+)?(?:same|identical)\s+(?:label\s+)?(?:photo|image)"
        + @"|mit\s+(?:dem\s+)?(?:gleichen|identischen)\s+(?:etikettenfoto|etikettenbild|foto|bild))";
    const string BarcodeTarget = @"(?<barcode>(?:(?:verified\s+)?" + Barcode + @"\s+match|(?:verifizierten\s+)?" + Barcode + @"[-\s]+treffer|" + MatchTarget
        + @"\s+(?:with\s+(?:the\s+)?(?:verified\s+)?|mit\s+(?:dem\s+)?(?:verifiziertem\s+|verifizierten\s+)?)" + Barcode + "))";
    const string NutrientConnector = @"(?:with|mit|and|und)";
    const string NutrientMatchTarget = @"(?:(?<firstAmount>" + PackAmount + ")" + PackAmountSeparator
        + "(?<firstUnit>" + PackUnit + ")" + PackTargetSeparator + "|(?!" + Container + @"\b))"
        + "(?:" + PackTarget + @"(?:\s+(?:" + SameLabelPackQualifier + "|" + SameLabelPhotoQualifier + "))?|" + Container + "|" + BarcodeTarget + ")";
    public static readonly string NutrientFirstChoicePattern = "(?<choiceLead>" + CatalogueChoiceLead + NutrientMatchTarget
        + @"\s+)(?<connector>" + NutrientConnector + @")\s+(?<nutrientTerm>" + NamedNutrients("nutrient")
        + @")\s+(?:at|of|bei|von)\s+(?<nutrientValue>" + PackAmount
        + @"[ \t]*(?:%|percent|prozent|" + GramsPerLitre + "|" + MilligramsPerLitrePattern + "|" + GramsPerKilogram + @"))(?=\s|[.!?]|$)";
    public static readonly string CatalogueChoicePattern = CatalogueChoiceLead
        + "(?:" + NutrientMatchTarget
        + @"(?:\s+" + NutrientConnector + @"\s+" + NutrientChoice("nutrient", "perLitre", "perKilogram")
        + @"(?:\s*,?\s+(?:and|und)\s+" + NutrientChoice("secondNutrient", "secondPerLitre", "secondPerKilogram") + ")?)?"
        + @"|" + MatchTarget + @"\s+" + PackQualifier + @"(?:" + PackSizeLabel + @"\s+(?:of|von)\s+)?"
        + @"(?<lastAmount>" + PackAmount + ")" + PackAmountSeparator + "(?<lastUnit>" + PackUnit + ")"
        + "(?:" + PackTargetSeparator + "(?:pack|packaging|gebinde|" + Container + "))?"
        + @"|" + MatchTarget + @"(?:\s*,\s*|\s+)(?<labelAgreement>(?:that|which)\s+(?:agrees\s+with|matches)\s+the\s+label|der\s+mit\s+dem\s+etikett\s+übereinstimmt)"
        + @"|" + MatchTarget + @"\s+(?:named|called|namens)\s+(?<name>""[^""\r\n]{1,160}""|[^""\r\n!?;]{1,160}?)"
        + @")(?:" + CatalogueQualifier + @")?[.!?]?$";

    public static string PositionReplyPattern { get; } = "^(?:" + string.Join("|", new (string Ordinal, string GermanStem, string Number)[]
    {
        ("first", "erst", "one|eins"),
        ("second", "zweit", "two|zwei"),
        ("third", "dritt", "three|drei"),
        ("fourth", "viert", "four|vier"),
        ("fifth", "fünft", "five|fünf"),
        ("sixth", "sechst", "six|sechs"),
        ("seventh", "siebt", "seven|sieben"),
        ("eighth", "acht", "eight|acht"),
        ("ninth", "neunt", "nine|neun"),
        ("tenth", "zehnt", "ten|zehn")
    }.Select((words, i) =>
    {
        var number = $"(?:{i + 1}|{words.Number})";
        const string match = @"(?:product\s+)?(?:match|treffer)";
        return $@"(?<position{i + 1}>the\s+{words.Ordinal}(?:\s+one)?|{words.Ordinal}\s+one"
            + $@"|den\s+{words.GermanStem}en|(?:die|das)\s+{words.GermanStem}e|(?:option|number|nummer)\s+{number}"
            + $@"|{OpenCommand}{Article}(?:(?:{words.Ordinal}|{words.GermanStem}en|{i + 1})\s+{match}"
            + $@"|{match}\s+(?:(?:number|nummer)\s+)?{number}))";
    })) + @")(?:,?\s+(?:please|bitte))?[.!?]?$";

    public sealed record Choice(ProductWebsiteImportMatchDto Match, string Context)
    {
        public string Label => Join(Match.Name, Context);
        public string? CompanyName => Match.Catalogue?.CompanyName;
        public bool? Active => Match.Catalogue?.Active;
        public IReadOnlyDictionary<string, string>? NutrientPercentageKeys => Match.Catalogue?.NutrientsPercentByMass
            ?.ToDictionary(entry => entry.Key, entry => NutrientKey(entry.Value));
        public IReadOnlyDictionary<string, string>? NutrientGramsPerLitreKeys => Match.Catalogue?.NutrientsGramsPerLitre
            ?.ToDictionary(entry => entry.Key, entry => NutrientKey(entry.Value));
        public IReadOnlyDictionary<string, string>? NutrientMilligramsPerLitreKeys => Match.Catalogue?.NutrientsGramsPerLitre
            ?.ToDictionary(entry => entry.Key, entry => NutrientKey(AgronomyUnitCatalog.Convert(entry.Value,
                Lib.Enums.Units.water_gl, Lib.Enums.Units.water_mgl)));
        public IReadOnlyList<string>? PackKeys => Match.Catalogue is { Pack: > 0, PackUnit: { } label }
            ? PackAliases(Match.Catalogue.Pack, label) : null;

        public string Readout(Func<string, string> text)
        {
            var packEvidence = Match.Catalogue switch
            {
                { LabelPackAndNutrientsAgree: true } => text("Printed pack size and comparable nutrients match"),
                { LabelPackMatches: true } => text("Printed pack size matches"),
                { LabelPackMatches: false } => text("Saved pack size differs"),
                _ => null
            };
            return Join(Label, Match.IdentityVerified ? text("Verified barcode match") : null,
                Match.HasSameUploadedLabelImage ? text("Identical label photo") : null, packEvidence,
                Match.Catalogue?.LabelNutrientsDiffer == true ? text("Verified nutrient data differs from the label") : null);
        }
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
        var positionReply = Regex.Match(text, PositionReplyPattern, CommandOptions);
        if (positionReply.Success)
        {
            var number = Enumerable.Range(1, 10).First(i => positionReply.Groups[$"position{i}"].Success);
            selection = choices.ElementAtOrDefault(number - 1);
            return true;
        }
        var choiceText = Regex.Replace(text, NutrientFirstChoicePattern,
            "${choiceLead}${connector} ${nutrientValue} ${nutrientTerm}", CommandOptions);
        var catalogueChoice = Regex.Match(choiceText, CatalogueChoicePattern, CommandOptions);
        var amount = catalogueChoice.Groups["firstAmount"].Success ? catalogueChoice.Groups["firstAmount"] : catalogueChoice.Groups["lastAmount"];
        var company = catalogueChoice.Groups["company"];
        var status = catalogueChoice.Groups["status"];
        var requestedName = catalogueChoice.Groups["name"];
        var nutrientAmount = catalogueChoice.Groups["nutrientAmount"];
        var barcode = catalogueChoice.Groups["barcode"].Success;
        var sameLabelPack = catalogueChoice.Groups["sameLabelPack"].Success;
        var sameLabelPhoto = catalogueChoice.Groups["sameLabelPhoto"].Success;
        var labelAgreement = catalogueChoice.Groups["labelAgreement"].Success;
        if (catalogueChoice.Success && (amount.Success || company.Success || status.Success || requestedName.Success || nutrientAmount.Success || barcode || sameLabelPack || sameLabelPhoto || labelAgreement))
        {
            var eligible = barcode ? choices.Where(choice => choice.Match.IdentityVerified) : choices.AsEnumerable();
            if (sameLabelPack)
                eligible = eligible.Where(choice => choice.Match.Catalogue?.LabelPackMatches == true);
            if (sameLabelPhoto)
                eligible = eligible.Where(choice => choice.Match.HasSameUploadedLabelImage);
            if (labelAgreement)
                eligible = eligible.Where(choice => choice.Match.Catalogue?.LabelPackAndNutrientsAgree == true);
            if (status.Success)
            {
                var active = !status.Value.StartsWith("in", StringComparison.OrdinalIgnoreCase);
                eligible = eligible.Where(choice => choice.Active == active);
            }
            if (requestedName.Success)
            {
                var productName = NormalizeLabel(requestedName.Value);
                eligible = eligible.Where(choice => string.Equals(NormalizeLabel(choice.Match.Name), productName, StringComparison.OrdinalIgnoreCase));
            }
            if (company.Success)
            {
                var companyName = NormalizeLabel(company.Value);
                eligible = eligible.Where(choice => choice.CompanyName is { } savedCompany
                    && string.Equals(NormalizeLabel(savedCompany), companyName, StringComparison.OrdinalIgnoreCase));
            }
            if (amount.Success)
            {
                var unit = catalogueChoice.Groups["firstUnit"].Success ? catalogueChoice.Groups["firstUnit"] : catalogueChoice.Groups["lastUnit"];
                var value = decimal.Parse(amount.Value.Replace(',', '.'), CultureInfo.InvariantCulture);
                var key = FormatPackKey(value, unit.Value);
                eligible = eligible.Where(choice => choice.PackKeys?.Contains(key, StringComparer.Ordinal) == true);
            }
            eligible = WithNutrient(eligible, catalogueChoice, "nutrient", "perLitre", "perKilogram");
            eligible = WithNutrient(eligible, catalogueChoice, "secondNutrient", "secondPerLitre", "secondPerKilogram");
            selection = eligible.Take(2).ToArray() is [var exactCatalogueChoice] ? exactCatalogueChoice : null;
            return true;
        }
        if (Regex.IsMatch(text, SingleMatchCommandPattern, CommandOptions))
        {
            selection = choices.Count == 1 ? choices[0] : null;
            return true;
        }
        var command = Regex.Match(text, "^" + OpenCommand + @"(?<target>[^\r\n]+)\z", CommandOptions);
        if (!command.Success) return false;
        var target = command.Groups["target"].Value;
        var name = NormalizeLabel(target);
        var unlabelled = NormalizeLabel(Regex.Replace(target,
            @"\A(?:(?:the\s+)?(?:product(?:\s+match)?|match)|(?:das\s+)?produkt|(?:den\s+)?treffer)\s+", "", CommandOptions));
        var matching = choices.Where(choice => new[] { choice.Match.Name, choice.Label }.Any(label =>
            string.Equals(NormalizeLabel(label), name, StringComparison.OrdinalIgnoreCase)
            || string.Equals(NormalizeLabel(label), unlabelled, StringComparison.OrdinalIgnoreCase))).Take(2).ToArray();
        selection = matching is [var exact] ? exact : null;
        return matching.Length > 0;
    }

    static IEnumerable<Choice> WithNutrient(IEnumerable<Choice> choices, Match match, string prefix, string perLitre, string perKilogram)
    {
        if (match.Groups[prefix + "Amount"] is not { Success: true } amount) return choices;
        var code = NutrientNames.First(nutrient => match.Groups[prefix + nutrient.Code].Success).Code;
        var concentration = match.Groups[perLitre].Success;
        var requested = decimal.Parse(amount.Value.Replace(',', '.'), CultureInfo.InvariantCulture);
        if (match.Groups[perKilogram].Success)
            requested = AgronomyUnitCatalog.Convert(requested, Lib.Enums.Units.soil_gkg, Lib.Enums.Units.soil_concentration_percent);
        else if (match.Groups[perLitre + "Milli"].Success)
            requested = AgronomyUnitCatalog.Convert(requested, Lib.Enums.Units.water_mgl, Lib.Enums.Units.water_gl);
        return choices.Where(choice => (concentration ? choice.Match.Catalogue?.NutrientsGramsPerLitre : choice.Match.Catalogue?.NutrientsPercentByMass)
            is { } saved && saved.TryGetValue(code, out var value) && value == requested);
    }

    public static string? ReadEarlierMatchCommand(string question)
    {
        var reply = Regex.Match(question.Trim(),
            @"\A(?:from the product matches|aus den produkttreffern)[\s,:–—-]+(?<command>\S[^\r\n]*)\z", CommandOptions);
        return reply.Success ? reply.Groups["command"].Value : null;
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

    static IReadOnlyList<string>? PackAliases(decimal pack, string label)
    {
        static AgronomyUnitDefinition? PhysicalUnit(string unit) => AgronomyUnitCatalog.FindExplicitMass(unit)
            ?? AgronomyUnitCatalog.FindExplicitVolume(unit);
        if (PhysicalUnit(label) is not { } source) return null;
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var unit in AgronomyUnitCatalog.All.Where(unit => unit.Type == source.Type))
        {
            if (!AgronomyUnitCatalog.TryConvertAtPrecision(pack, source.Id, unit.Id, 6, out var candidate)
                || candidate is not > 0 || candidate >= 1_000_000_000_000m || candidate != decimal.Round(candidate.Value, 6)
                || !AgronomyUnitCatalog.TryConvert(candidate, unit.Id, source.Id, out var roundTrip) || roundTrip != pack) continue;
            foreach (var alias in unit.Aliases.Prepend(unit.Name).Prepend(unit.Symbol).Prepend(unit.DisplaySymbol))
                if (PhysicalUnit(alias)?.Id == unit.Id) keys.Add(FormatPackKey(candidate.Value, alias));
        }
        return keys.Count == 0 ? null : keys.Order(StringComparer.Ordinal).ToArray();
    }

    static string FormatPackKey(decimal amount, string unit)
        => amount.ToString("0.######", CultureInfo.InvariantCulture) + " "
            + Regex.Replace(unit.Trim().ToLowerInvariant(), @"\s+", " ");

    static string NutrientKey(decimal amount) => amount.ToString("0.############################", CultureInfo.InvariantCulture);

    static string NormalizeLabel(string value)
        => Regex.Replace(value.Trim().Trim('"', '“', '”', '„').Trim().Normalize(), @"\s+", " ");

    static string Join(params string?[] parts) => string.Join(" · ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
}
