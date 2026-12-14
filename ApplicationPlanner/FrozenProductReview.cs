using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Lib.Utilities;
using static AmsRecords.ApplicationPlanner.ApplicationPlannerDtos;

namespace AmsRecords.ApplicationPlanner;

public static class FrozenProductReview
{
    const string HandlingSetting = @"(?<setting>physical\s+form|application\s+method|physische\s+form|anwendungsart)";
    public const string HandlingInstructionPattern =
        @"^\s*(?:(?:please|bitte)[ ,]+)?(?:set|change|setze|ändere)\s+(?:(?:the|die)\s+)?"
        + HandlingSetting + @"\s+(?:for|of|für|von)\s+"
        + """(?<product>["“„][^"“”\r\n]{1,250}["“”]|[^"“”„\r\n;?]{1,250}?)(?:\s+(?:to|auf)(?:\s+(?<value>[^\r\n;?]{1,100}?))?)?\s*[.!?]?\s*$""";

    public const string HandlingReplyPattern = @"^\s*" + HandlingSetting + @"\s*:\s*";
    const string ProductText = """["“„][^"“”\r\n]{1,250}["“”]|[^"“”„\r\n;?]{1,250}?""";
    public const string DetailsInstructionPattern =
        @"^\s*(?:(?:please|bitte)[ ,]+)?(?:(?:make\s+(?:(?:the\s+)?(?:frozen|captured)\s+product\s+)?"
        + @"|(?:mache|setze)\s+(?:das\s+(?:eingefrorene|erfasste)\s+produkt\s+)?)(?<product>" + ProductText + ")"
        + @"\s+(?:auf\s+)?(?<state>unavailable|available|nicht\s+verfügbar|verfügbar)\s+(?:in\s+this\s+draft|in\s+diesem\s+entwurf)"
        + @"|(?:(?<rename>rename\s+(?:the\s+)?(?:frozen|captured)\s+product|benenne\s+(?:das\s+)?(?:eingefrorene|erfasste)\s+produkt)\s+"
        + @"|(?:set|change|setze|ändere)\s+(?:(?:the|den)\s+)?(?:product\s+purpose|produktzweck)\s+(?:for|of|für|von)\s+)"
        + "(?<detailProduct>" + ProductText + @")(?:\s+(?:to|auf|um\s+in)(?:\s+(?<value>" + ProductText + @"))?)?)\s*[.!?]?\s*$";

    public const string DetailsReplyPattern = @"^\s*(?:(?<rename>product\s+name|produktname)|product\s+purpose|produktzweck)\s*:\s*"
        + "(?<value>" + ProductText + @")?\s*[.!?]?\s*$";

    public static readonly Regex DetailsInstruction = new(DetailsInstructionPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    public static readonly Regex DetailsReply = new(DetailsReplyPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    public const string ProductNamePrompt = "What should the captured product be called? Reply with Product name: followed by the name.";
    public const string ProductPurposePrompt = "What is the new purpose of the captured product? Reply with Product purpose: followed by the purpose.";
    public const string PhysicalFormPrompt = "Which physical form should I use for this captured product?";
    public const string ApplicationMethodPrompt = "Which application method should I use for this captured product?";

    public static readonly Regex HandlingInstruction = new(HandlingInstructionPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static readonly Regex HandlingReply = new(HandlingReplyPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static string Stamp(ApplicationPlanProductSnapshotDto product, bool includePrice = true)
        => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(includePrice ? product : product with { UnitCost = 0m })));

    public static string ComparisonStamp(ApplicationPlanProductSnapshotDto draft, UpdateApplicationPlanProductSnapshotDto catalogue)
        => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            Draft = draft with { UnitCost = 0m },
            Catalogue = catalogue with { UnitCost = 0m }
        })));

    // Compare values the planner can update from the source. Inventory stays
    // local to the draft; prices are managed separately by procurement.
    public static bool Differs(ApplicationPlanProductSnapshotDto frozen, UpdateApplicationPlanProductSnapshotDto current) =>
        Differences(frozen, current).Count > 0;

    public static HashSet<string> Differences(ApplicationPlanProductSnapshotDto frozen, UpdateApplicationPlanProductSnapshotDto current)
    {
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(string key, bool differs) { if (differs) keys.Add(key); }
        Add("name", !SameText(frozen.ProductName, current.ProductName));
        Add("type", !SameText(frozen.ProductTypeName, current.ProductTypeName));
        Add("physical-form", frozen.PhysicalForm.GetValueOrDefault() != current.PhysicalForm.GetValueOrDefault());
        Add("application-method", frozen.ApplicationMethod.GetValueOrDefault() != current.ApplicationMethod.GetValueOrDefault());
        Add("rate-unit", !SameText(frozen.RateUnit, current.RateUnit));
        Add("rate", frozen.RecommendedRate != current.RecommendedRate);
        Add("density", frozen.DensityKgPerL != current.DensityKgPerL);
        Add("pack-size", frozen.PackSize != current.PackSize);
        Add("pack-unit", !AgronomyUnitCatalog.UnitLabelsEqual(frozen.PackUnitLabel.Trim(), current.PackUnitLabel.Trim()));
        Add("availability", frozen.IsAvailable != current.IsAvailable);
        var existing = ToInputs(frozen).ToLookup(n => n.NutrientCode, StringComparer.OrdinalIgnoreCase);
        var proposed = current.Nutrients.ToLookup(n => n.NutrientCode, StringComparer.OrdinalIgnoreCase);
        foreach (var code in existing.Select(g => g.Key).Concat(proposed.Select(g => g.Key)).Distinct(StringComparer.OrdinalIgnoreCase))
            Add("nutrient:" + code, !Order(existing[code].Select(Value)).SequenceEqual(Order(proposed[code].Select(Value))));
        return keys;
    }

    public static UpdateApplicationPlanProductNutrientSnapshotDto[] ToInputs(ApplicationPlanProductSnapshotDto frozen) =>
        frozen.Nutrients.Select(n => new UpdateApplicationPlanProductNutrientSnapshotDto(n.SourceNutrientPubId, n.NutrientCode, n.NutrientName,
            n.AnalysisAmount, n.AnalysisBasis, n.AnalysisSource, n.IsVerified)).ToArray();

    private static NutrientValue Value(UpdateApplicationPlanProductNutrientSnapshotDto n) =>
        new(n.SourceNutrientPubId, n.NutrientCode, n.NutrientName, n.AnalysisAmount, n.AnalysisBasis, n.AnalysisSource, n.IsVerified);

    public static UpdateApplicationPlanProductSnapshotDto CopyRow(
        UpdateApplicationPlanProductSnapshotDto target, UpdateApplicationPlanProductSnapshotDto source, string key)
    {
        bool Matches(UpdateApplicationPlanProductNutrientSnapshotDto n) => string.Equals(n.NutrientCode, key[9..], StringComparison.OrdinalIgnoreCase);
        return key switch
        {
            "name" => target with { ProductName = source.ProductName },
            "type" => target with { ProductTypeName = source.ProductTypeName },
            "physical-form" => target with { PhysicalForm = source.PhysicalForm.GetValueOrDefault() },
            "application-method" => target with { ApplicationMethod = source.ApplicationMethod.GetValueOrDefault() },
            "rate-unit" => target with { RateUnit = source.RateUnit },
            "rate" => target with { RecommendedRate = source.RecommendedRate },
            "density" => target with { DensityKgPerL = source.DensityKgPerL },
            "pack-size" => target with { PackSize = source.PackSize },
            "pack-unit" => target with { PackUnitLabel = source.PackUnitLabel },
            "availability" => target with { IsAvailable = source.IsAvailable },
            _ when key.StartsWith("nutrient:", StringComparison.Ordinal) => target with
            {
                Nutrients = target.Nutrients.Where(n => !Matches(n)).Concat(source.Nutrients.Where(Matches)).ToArray()
            },
            _ => target
        };
    }

    public static UpdateApplicationPlanProductSnapshotDto ToUpdate(Guid plan, ApplicationPlanProductSnapshotDto frozen)
        => new(plan, frozen.PubId, frozen.ProductName, frozen.ProductTypeName, frozen.RateUnit, frozen.RecommendedRate,
            frozen.DensityKgPerL, frozen.PackSize, frozen.PackUnitLabel, frozen.UnitCost, frozen.InventoryQuantitySnapshot,
            frozen.IsAvailable, ToInputs(frozen), frozen.PhysicalForm, frozen.ApplicationMethod);

    public static bool CanCopyAmount(string row, ApplicationPlanProductSnapshotDto draft, UpdateApplicationPlanProductSnapshotDto catalogue)
        => row switch
        {
            "rate" => !string.IsNullOrWhiteSpace(draft.RateUnit) && SameText(draft.RateUnit, catalogue.RateUnit),
            "pack-size" => !string.IsNullOrWhiteSpace(draft.PackUnitLabel)
                && AgronomyUnitCatalog.UnitLabelsEqual(draft.PackUnitLabel.Trim(), catalogue.PackUnitLabel.Trim()),
            _ => true
        };

    public static bool CanWriteCatalogue(string row, ApplicationPlanProductSnapshotDto draft,
        UpdateApplicationPlanProductSnapshotDto catalogue, AmsRecords.Products.ProductsDtos.ProductFormDto master)
    {
        if (!row.StartsWith("nutrient:", StringComparison.Ordinal))
            return row is "name" or "type" or "physical-form" or "application-method" or "rate"
                or "rate-unit" or "density" or "pack-size" or "pack-unit" or "availability";
        bool Matches(string code) => string.Equals(code, row[9..], StringComparison.OrdinalIgnoreCase);
        var from = draft.Nutrients.Where(n => Matches(n.NutrientCode)).ToArray();
        var to = catalogue.Nutrients.Where(n => Matches(n.NutrientCode)).ToArray();
        if (from.Length > 1 || to.Length > 1) return false;
        // A missing nutrient can be added only with a real catalogue identity.
        return to.Length == 1
            ? to[0].SourceNutrientPubId is Guid id && master.Nutrients.Count(n => n.NutrientPubId == id) == 1
            : from.Length == 1 && from[0].SourceNutrientPubId is Guid sourceId && master.Nutrients.All(n => n.NutrientPubId != sourceId);
    }

    // Cautious recommendations: fill a gap or prefer a verified declaration.
    // Deliberate differences remain unchanged until the planner decides.
    public static string Recommend(string row, ApplicationPlanProductSnapshotDto draft,
        UpdateApplicationPlanProductSnapshotDto catalogue, bool canWriteCatalogue)
    {
        bool draftMissing = row switch
        {
            "physical-form" => draft.PhysicalForm is null or Lib.Planning.ProductPhysicalForm.Unspecified,
            "application-method" => draft.ApplicationMethod is null or Lib.Planning.ProductApplicationMethod.Unspecified,
            "density" => draft.DensityKgPerL is null,
            "type" => string.IsNullOrWhiteSpace(draft.ProductTypeName),
            "rate-unit" => string.IsNullOrWhiteSpace(draft.RateUnit),
            _ => false
        };
        bool catalogueMissing = row switch
        {
            "physical-form" => catalogue.PhysicalForm is null or Lib.Planning.ProductPhysicalForm.Unspecified,
            "application-method" => catalogue.ApplicationMethod is null or Lib.Planning.ProductApplicationMethod.Unspecified,
            "density" => catalogue.DensityKgPerL is null,
            "type" => string.IsNullOrWhiteSpace(catalogue.ProductTypeName),
            "rate-unit" => string.IsNullOrWhiteSpace(catalogue.RateUnit),
            _ => false
        };
        if (row.StartsWith("nutrient:", StringComparison.Ordinal))
        {
            var old = draft.Nutrients.Where(n => string.Equals(n.NutrientCode, row[9..], StringComparison.OrdinalIgnoreCase)).ToArray();
            var next = catalogue.Nutrients.Where(n => string.Equals(n.NutrientCode, row[9..], StringComparison.OrdinalIgnoreCase)).ToArray();
            if (old.Length > 1 || next.Length > 1) return "";
            if (next.Length == 1 && (old.Length == 0 || next[0].IsVerified && !old[0].IsVerified)) return PlanProductRowChoice.Draft;
            if (canWriteCatalogue && old.Length == 1 && (next.Length == 0 || old[0].IsVerified && !next[0].IsVerified)) return PlanProductRowChoice.Catalogue;
        }
        return draftMissing && !catalogueMissing ? PlanProductRowChoice.Draft
            : canWriteCatalogue && catalogueMissing && !draftMissing ? PlanProductRowChoice.Catalogue : "";
    }

    static bool SameText(string? left, string? right) =>
        string.Equals(left?.Trim() ?? "", right?.Trim() ?? "", StringComparison.Ordinal);

    static IEnumerable<NutrientValue> Order(IEnumerable<NutrientValue> values) => values
        .OrderBy(n => n.Code, StringComparer.Ordinal).ThenBy(n => n.Name, StringComparer.Ordinal)
        .ThenBy(n => n.SourceId).ThenBy(n => n.Basis, StringComparer.Ordinal).ThenBy(n => n.Amount)
        .ThenBy(n => n.Source, StringComparer.Ordinal).ThenBy(n => n.Verified);

    private sealed record NutrientValue(Guid? SourceId, string Code, string Name, decimal Amount,
        string Basis, string Source, bool Verified);
}
