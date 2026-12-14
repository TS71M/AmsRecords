using System.ComponentModel;
using System.Globalization;
using Lib.Constants;
using Lib.Planning;
using Lib.Utilities;
using AmsRecords.Procural;
using static AmsRecords.AppImages.AppImageDtos;

namespace AmsRecords.Products;

public static class ProductsDtos
{
    public const int MaximumCaptureReviewTokenLength = 5120;

    public sealed record ProductPhotoImportRequestDto([param: Required, MaxLength(Lib.Images.PhotoUploadPolicy.MaximumOriginalBase64Length)] string ImageBase64);
    public sealed record ProductImageImportPreviewDto([property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("imageBase64")] string ImageBase64, [property: JsonPropertyName("contentType")] string ContentType);
    public sealed record ProductImageAttachmentDto(Guid PubId, Guid ProductPubId, string Kind, string Name,
        DateTime? UploadedAt, Guid? ImagePubId, bool CanReadImage);
    public sealed record ProductImageAttachmentPageDto(Guid CompanyPubId, Guid ProductPubId,
        IReadOnlyList<ProductImageAttachmentDto> Attachments, bool HasMore, int? NextOffset);
    public sealed record ProductCatalogueIdentityDto(Guid PubId, Guid IbuPubId, Guid? FieldPubId, string Name, bool Active);
    public sealed record ProductCataloguePageDto(IReadOnlyList<ProductCatalogueIdentityDto> Products, bool HasMore, int? NextOffset);
    public sealed record ProductImportCompletionRequest(ProductWebsiteImportPreviewDto Preview, string? OriginalImageBase64 = null,
        IReadOnlyList<string>? ReviewedNitrogenForms = null);
    public sealed record ProductImportCompletionDto(IReadOnlyList<string> Warnings)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool RetryableFailures { get; init; }
    }
    public sealed record ProductListImportItemDto(Guid Id, ProductWebsiteImportPreviewDto Preview,
        IReadOnlyList<int> SourceRows, string? SourceUnit, Guid? CreatedProductPubId = null, string? CreatedName = null,
        Guid? SuggestedAccountPubId = null)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyDictionary<int, ProductListSourceReadingDto>? SourceReadings { get; init; }
    }
    public sealed record ProductListSourceReadingDto(string Text, bool NameSuppliedByUser);
    public sealed record ProductListRecoveryScopeDto(Guid IbuPubId, Guid? OriginFieldPubId, Guid? CatalogueFieldPubId,
        string SourceImageSha256);
    public sealed record ProductListImportPreviewDto(Guid IbuPubId, string IbuName,
        IReadOnlyList<ProductListImportItemDto> Items, ProductImageImportPreviewDto SourcePhoto,
        string SourceImageSha256, IReadOnlyList<string> Notes, Guid? AssignmentFieldPubId = null,
        IReadOnlyList<Guid>? AllowedFieldPubIds = null)
    {
        public static readonly TimeSpan ReviewLifetime = TimeSpan.FromHours(24);

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? RecoveryInstruction { get; init; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ProductListRecoveryScopeDto? RecoveryScope { get; init; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid? ColumnsContinuationId { get; init; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid? ColumnsOriginFieldPubId { get; init; }
    }
    #region Products

    public record ProductMiniDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("name")] string Name
    );

    public record ProductListDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("ibuPubId")] Guid IbuPubId,
        [property: JsonPropertyName("fieldPubId")] Guid? FieldPubId,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("accountName")] string AccountName,
        [property: JsonPropertyName("productTypeName")] string ProductTypeName,
        [property: JsonPropertyName("active")] bool Active,
        [property: JsonPropertyName("packSize")] string PackSize,
        [property: JsonPropertyName("pricePerUnit")] string PricePerUnit,
        [property: JsonPropertyName("image")] string? Image,
        [property: JsonPropertyName("ownerName")] string OwnerName = "",
        [property: JsonPropertyName("packUnitLabel")] string? PackUnitLabel = null
    );

    public sealed record ProductFormDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("ibuPubId")] Guid IbuPubId,
        [property: JsonPropertyName("fieldPubId")] Guid? FieldPubId,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("active")] bool Active,
        [property: JsonPropertyName("accountPubId")] Guid AccountPubId,
        [property: JsonPropertyName("accountName")] string AccountName,
        [property: JsonPropertyName("productTypePubId")] Guid? ProductTypePubId,
        [property: JsonPropertyName("productTypeName")] string ProductTypeName,
        [property: JsonPropertyName("rate")] decimal Rate,
        [property: JsonPropertyName("recommendedRate")] decimal RecommendedRate,
        [property: JsonPropertyName("unitWeightPubId")] Guid UnitWeightPubId,
        [property: JsonPropertyName("unitSurfacePubId")] Guid UnitSurfacePubId,
        [property: JsonPropertyName("unitPackPubId")] Guid UnitPackPubId,
        [property: JsonPropertyName("unitWeightLabel")] string UnitWeightLabel,
        [property: JsonPropertyName("unitSurfaceLabel")] string UnitSurfaceLabel,
        [property: JsonPropertyName("unitPackLabel")] string UnitPackLabel,
        [property: JsonPropertyName("price")] decimal Price,
        [property: JsonPropertyName("pack")] decimal Pack,
        [property: JsonPropertyName("highlight")] bool Highlight,
        [property: JsonPropertyName("alarm")] decimal Alarm,
        [property: JsonPropertyName("isPgr")] bool IsPgr,
        [property: JsonPropertyName("image")] string? Image,
        [property: JsonPropertyName("imagePubId")] Guid? ImagePubId,
        [property: JsonPropertyName("sdsName")] string SdsName,
        [property: JsonPropertyName("sdsPath")] string SdsPath,
        [property: JsonPropertyName("sdsUploadDt")] DateTime? SdsUploadDt,
        [property: JsonPropertyName("sdsSize")] int? SdsSize,
        [property: JsonPropertyName("nutrients")] List<ProductNutrientDto> Nutrients,
        [property: JsonPropertyName("supplements")] List<ProductSupplementDto> Supplements,
        [property: JsonPropertyName("labels")] List<ProductLabelDto> Labels,
        [property: JsonPropertyName("densityKgPerL")] decimal? DensityKgPerL = null,
        IReadOnlyList<ProductAllowedFieldDto>? AllowedFields = null,
        ProductHandlingDto? Handling = null
    );

    public sealed record ProductAllowedFieldDto(Guid PubId, string Name);

    // A missing object preserves the handling saved by newer catalogue clients.
    public sealed record ProductHandlingDto(ProductPhysicalForm PhysicalForm = ProductPhysicalForm.Unspecified,
        ProductApplicationMethod ApplicationMethod = ProductApplicationMethod.Unspecified)
    {
        public bool IsValid() => Enum.IsDefined(PhysicalForm) && Enum.IsDefined(ApplicationMethod);
    }

    public sealed record ProductCreateDto(
        [property: JsonPropertyName("ibuPubId")] Guid IbuPubId,
        [property: JsonPropertyName("fieldPubId")] Guid? FieldPubId,
        [property: JsonPropertyName("accountPubId"), DisplayName("Account")]
        [param: Display(Name = "Account")] Guid AccountPubId,
        [property: JsonPropertyName("productTypePubId")] Guid? ProductTypePubId,
        [property: JsonPropertyName("name")]
        [property: DisplayName("Product Name")]
        [param: Required]
        [param: MaxLength(250)]
        string Name,
        [property: JsonPropertyName("active")] bool Active,
        [property: JsonPropertyName("rate")] decimal Rate,
        [property: JsonPropertyName("recommendedRate")] decimal RecommendedRate,
        [property: JsonPropertyName("unitWeightPubId")] Guid UnitWeightPubId,
        [property: JsonPropertyName("unitSurfacePubId")] Guid UnitSurfacePubId,
        [property: JsonPropertyName("price")] decimal Price,
        [property: JsonPropertyName("pack")] decimal Pack,
        [property: JsonPropertyName("unitPackPubId")] Guid UnitPackPubId,
        [property: JsonPropertyName("highlight")] bool Highlight,
        [property: JsonPropertyName("alarm")] decimal Alarm,
        [property: JsonPropertyName("isPgr")] bool IsPgr,
        [property: JsonPropertyName("imageSourceUrl")][param: MaxLength(1000)] string? ImageSourceUrl = null,
        [property: JsonPropertyName("sdsName")][param: MaxLength(250)] string? SdsName = null,
        [property: JsonPropertyName("sdsPath")][param: MaxLength(1000)] string? SdsPath = null,
        [property: JsonPropertyName("sdsSize")] int? SdsSize = null,
        [property: JsonPropertyName("sdsUploadDt")] DateTime? SdsUploadDt = null,
        [property: JsonPropertyName("densityKgPerL")] decimal? DensityKgPerL = null,
        [property: JsonPropertyName("captureReviewToken")][param: MaxLength(MaximumCaptureReviewTokenLength)] string? CaptureReviewToken = null,
        IReadOnlyList<Guid>? AllowedFieldPubIds = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ProductHandlingDto? Handling = null)
    {
        public AppImageCreateDto ImageCreateDto { get; set; } = new(null, ImageCategories.Products);
    }

    public sealed record ProductUpdateDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("ibuPubId")] Guid IbuPubId,
        [property: JsonPropertyName("fieldPubId")] Guid? FieldPubId,
        [property: JsonPropertyName("accountPubId"), DisplayName("Account")]
        [param: Display(Name = "Account")] Guid AccountPubId,
        [property: JsonPropertyName("productTypePubId")] Guid? ProductTypePubId,
        [property: JsonPropertyName("name")]
        [property: DisplayName("Product Name")]
        [param: Required]
        [param: MaxLength(250)]
        string Name,
        [property: JsonPropertyName("active")] bool Active,
        [property: JsonPropertyName("rate")] decimal Rate,
        [property: JsonPropertyName("recommendedRate")] decimal RecommendedRate,
        [property: JsonPropertyName("unitWeightPubId")] Guid UnitWeightPubId,
        [property: JsonPropertyName("unitSurfacePubId")] Guid UnitSurfacePubId,
        [property: JsonPropertyName("price")] decimal Price,
        [property: JsonPropertyName("pack")] decimal Pack,
        [property: JsonPropertyName("unitPackPubId")] Guid UnitPackPubId,
        [property: JsonPropertyName("highlight")] bool Highlight,
        [property: JsonPropertyName("alarm")] decimal Alarm,
        [property: JsonPropertyName("isPgr")] bool IsPgr,
        [property: JsonPropertyName("imagePubId")] Guid? ImagePubId = null,
        [property: JsonPropertyName("imageSourceUrl")][param: MaxLength(1000)] string? ImageSourceUrl = null,
        [property: JsonPropertyName("sdsName")][param: MaxLength(250)] string? SdsName = null,
        [property: JsonPropertyName("sdsPath")][param: MaxLength(1000)] string? SdsPath = null,
        [property: JsonPropertyName("sdsSize")] int? SdsSize = null,
        [property: JsonPropertyName("sdsUploadDt")] DateTime? SdsUploadDt = null,
        [property: JsonPropertyName("densityKgPerL")] decimal? DensityKgPerL = null,
        IReadOnlyList<Guid>? AllowedFieldPubIds = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ProductHandlingDto? Handling = null)
    {
        public AppImageCreateDto ImageCreateDto { get; set; } = new(null, ImageCategories.Products);
        [StringLength(64)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? RateReviewVersion { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool RequireDensityBaseline { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public decimal? ExpectedDensityKgPerL { get; set; }
        // A reviewed source can deliberately supply the same numbers in different units.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool UseEnteredRates { get; set; }
    }

    public record ProductSupplierDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("productName")] string ProductName,
        [property: JsonPropertyName("supplierPubId")] Guid SupplierPubId,
        [property: JsonPropertyName("supplierName")] string SupplierName,
        [property: JsonPropertyName("supplierProductCode")] string SupplierProductCode,
        [property: JsonPropertyName("packSize")] decimal? PackSize,
        [property: JsonPropertyName("unitPrice")] decimal? UnitPrice,
        [property: JsonPropertyName("currencyCode")] string CurrencyCode,
        [property: JsonPropertyName("leadTimeDays")] int? LeadTimeDays,
        [property: JsonPropertyName("minimumOrderQty")] decimal? MinimumOrderQty,
        [property: JsonPropertyName("isPreferred")] bool IsPreferred,
        [property: JsonPropertyName("canRequestPrice")] bool CanRequestPrice,
        [property: JsonPropertyName("canOrder")] bool CanOrder,
        [property: JsonPropertyName("isActive")] bool IsActive,
        [property: JsonPropertyName("notes")] string Notes,
        [property: JsonPropertyName("productActive")] bool ProductActive = true,
        [property: JsonPropertyName("productFieldPubId")] Guid? ProductFieldPubId = null,
        IReadOnlyList<Guid>? ProductAllowedFieldPubIds = null,
        Guid? SupplierFieldPubId = null,
        string? TermsUnitLabelSnapshot = null,
        string? CurrentPackUnitLabel = null
    )
    {
        [JsonIgnore]
        public bool TermsNeedUnitReview => TermsUnitLabelSnapshot is not null && CurrentPackUnitLabel is not null
            && !ProcurementReceivingPolicy.SameQuantityUnit(TermsUnitLabelSnapshot, CurrentPackUnitLabel);

        public bool SupportsOrdering(Guid fieldPubId) => CanOrder && !TermsNeedUnitReview && AvailableFor(fieldPubId);
        public bool SupportsEnquiries(Guid fieldPubId) => CanRequestPrice && AvailableFor(fieldPubId);
        bool AvailableFor(Guid fieldPubId) => IsActive && ProductActive
            && (!SupplierFieldPubId.HasValue || SupplierFieldPubId == fieldPubId)
            && (ProductAllowedFieldPubIds is { Count: > 0 } fields ? fields.Contains(fieldPubId)
                : !ProductFieldPubId.HasValue || ProductFieldPubId == fieldPubId);
    }

    public record ProductSupplierCreateDto(
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("supplierPubId"), DisplayName("Supplier")][param: Display(Name = "Supplier")] Guid SupplierPubId,
        [property: JsonPropertyName("supplierProductCode"), DisplayName("Supplier product code")]
        [param: Display(Name = "Supplier product code"), MaxLength(100)] string? SupplierProductCode,
        [property: JsonPropertyName("packSize")] decimal? PackSize,
        [property: JsonPropertyName("unitPrice")] decimal? UnitPrice,
        [property: JsonPropertyName("currencyCode"), DisplayName("Currency")]
        [param: Display(Name = "Currency"), MaxLength(3)] string? CurrencyCode,
        [property: JsonPropertyName("leadTimeDays")] int? LeadTimeDays,
        [property: JsonPropertyName("minimumOrderQty")] decimal? MinimumOrderQty,
        [property: JsonPropertyName("isPreferred")] bool IsPreferred,
        [property: JsonPropertyName("canRequestPrice")] bool CanRequestPrice,
        [property: JsonPropertyName("canOrder")] bool CanOrder,
        [property: JsonPropertyName("isActive")] bool IsActive,
        [property: JsonPropertyName("notes")][param: MaxLength(500)] string? Notes,
        [param: MaxLength(20)] string? TermsUnitLabel = null
    );

    public record ProductSupplierUpdateDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("supplierPubId"), DisplayName("Supplier")][param: Display(Name = "Supplier")] Guid SupplierPubId,
        [property: JsonPropertyName("supplierProductCode"), DisplayName("Supplier product code")]
        [param: Display(Name = "Supplier product code"), MaxLength(100)] string? SupplierProductCode,
        [property: JsonPropertyName("packSize")] decimal? PackSize,
        [property: JsonPropertyName("unitPrice")] decimal? UnitPrice,
        [property: JsonPropertyName("currencyCode"), DisplayName("Currency")]
        [param: Display(Name = "Currency"), MaxLength(3)] string? CurrencyCode,
        [property: JsonPropertyName("leadTimeDays")] int? LeadTimeDays,
        [property: JsonPropertyName("minimumOrderQty")] decimal? MinimumOrderQty,
        [property: JsonPropertyName("isPreferred")] bool IsPreferred,
        [property: JsonPropertyName("canRequestPrice")] bool CanRequestPrice,
        [property: JsonPropertyName("canOrder")] bool CanOrder,
        [property: JsonPropertyName("isActive")] bool IsActive,
        [property: JsonPropertyName("notes")][param: MaxLength(500)] string? Notes,
        [param: MaxLength(20)] string? TermsUnitLabel = null
    );

    #endregion

    #region Product Nutrients

    public record NutrientLookupDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("orderNumber")] int OrderNumber,
        [property: JsonPropertyName("code")] string Code = ""
    );

    public record ProductNutrientDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("nutrientPubId")] Guid NutrientPubId,
        [property: JsonPropertyName("nutrientName")] string NutrientName,
        [property: JsonPropertyName("amount")] decimal Amount,
        [property: JsonPropertyName("analysisBasis")] string AnalysisBasis = "PercentByMass",
        [property: JsonPropertyName("analysisSource")] string AnalysisSource = "",
        [property: JsonPropertyName("isVerified")] bool IsVerified = false,
        [property: JsonPropertyName("forms")] IReadOnlyList<ProductNutrientFormDto>? Forms = null
    );

    public sealed record ProductNutrientFormDto(string FormCode, string Label, decimal Amount, bool IsMinimum);
    public const int MaximumNutrientConfirmationRows = 100;
    public sealed record ProductNutrientConfirmationDto(
        [param: Required, MinLength(1), MaxLength(MaximumNutrientConfirmationRows)] List<ProductNutrientConfirmationRowDto> Rows);
    public sealed record ProductNutrientConfirmationRowDto(Guid PubId, Guid NutrientPubId,
        [param: Required] decimal? Amount, [param: Required, MaxLength(32)] string AnalysisBasis,
        [param: MaxLength(250)] string? AnalysisSource);

    public sealed record ProductNitrogenFormSaveDto(Guid ProductPubId,
        [param: Required, MaxLength(24)] string FormCode,
        [param: Required] decimal? Amount, bool IsMinimum = false,
        [param: MaxLength(24)] string? OriginalFormCode = null,
        [param: MaxLength(ProductNutrientEntryUnits.MaximumCustomRatioTokenLength)] string? EntryUnit = null);

    public record ProductNutrientCreateDto(
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("nutrientPubId"), DisplayName("Nutrient")][param: Display(Name = "Nutrient")] Guid NutrientPubId,
        [property: JsonPropertyName("amount")] decimal Amount,
        [property: JsonPropertyName("analysisBasis")] string AnalysisBasis = "PercentByMass",
        [property: JsonPropertyName("analysisSource")][param: MaxLength(250)] string AnalysisSource = "",
        [property: JsonPropertyName("isVerified")] bool IsVerified = false
    );

    public record ProductNutrientUpdateDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("nutrientPubId"), DisplayName("Nutrient")][param: Display(Name = "Nutrient")] Guid NutrientPubId,
        [property: JsonPropertyName("amount")] decimal Amount,
        [property: JsonPropertyName("analysisBasis")] string AnalysisBasis = "PercentByMass",
        [property: JsonPropertyName("analysisSource")][param: MaxLength(250)] string AnalysisSource = "",
        [property: JsonPropertyName("isVerified")] bool IsVerified = false
    );

    #endregion

    #region Product Supplements

    public record ProductSupplementDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("category")] string Category,
        [property: JsonPropertyName("amount")] decimal? Amount,
        [property: JsonPropertyName("unitText")] string UnitText,
        [property: JsonPropertyName("notes")] string Notes
    );

    public record ProductSupplementCreateDto(
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("name")][param: Required][param: MaxLength(150)] string Name,
        [property: JsonPropertyName("category")][param: MaxLength(50)] string? Category,
        [property: JsonPropertyName("amount")] decimal? Amount,
        [property: JsonPropertyName("unitText")][param: MaxLength(50)] string? UnitText,
        [property: JsonPropertyName("notes")][param: MaxLength(500)] string? Notes
    );

    public record ProductSupplementUpdateDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("name")][param: Required][param: MaxLength(150)] string Name,
        [property: JsonPropertyName("category")][param: MaxLength(50)] string? Category,
        [property: JsonPropertyName("amount")] decimal? Amount,
        [property: JsonPropertyName("unitText")][param: MaxLength(50)] string? UnitText,
        [property: JsonPropertyName("notes")][param: MaxLength(500)] string? Notes
    );

    #endregion

    #region Product Labels

    public record ProductLabelDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("path")] string Path,
        [property: JsonPropertyName("size")] int Size,
        [property: JsonPropertyName("uploadDt")] DateTime UploadDt,
        [property: JsonPropertyName("imagePubId")] Guid? ImagePubId,
        [property: JsonPropertyName("image")] string? Image
    );

    public sealed record ProductLabelCreateDto(
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("name")][param: Required][param: MaxLength(250)] string Name,
        [property: JsonPropertyName("imageSourceUrl")][param: MaxLength(1000)] string? ImageSourceUrl = null)
    {
        public AppImageCreateDto ImageCreateDto { get; set; } = new(null, ImageCategories.Products);
    }

    public sealed record ProductLabelUpdateDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("name")][param: Required][param: MaxLength(250)] string Name,
        [property: JsonPropertyName("imagePubId")] Guid? ImagePubId = null,
        [property: JsonPropertyName("imageSourceUrl")][param: MaxLength(1000)] string? ImageSourceUrl = null)
    {
        public AppImageCreateDto ImageCreateDto { get; set; } = new(null, ImageCategories.Products);
    }

    #endregion

    #region Product Website Import

    public record ProductWebsiteImportRequestDto(
        [property: JsonPropertyName("websiteUrl")][MaxLength(1000)] string WebsiteUrl,
        [property: JsonPropertyName("ibuPubId")] Guid IbuPubId
    );

    public record ProductWebsiteImportNutrientDto(
        [property: JsonPropertyName("nutrientPubId")] Guid? NutrientPubId,
        [property: JsonPropertyName("nutrientName")] string NutrientName,
        [property: JsonPropertyName("sourceName")] string SourceName,
        [property: JsonPropertyName("amount")] decimal Amount,
        [property: JsonPropertyName("isMatched")] bool IsMatched,
        [property: JsonPropertyName("declaredCode")] string? DeclaredCode = null,
        [property: JsonPropertyName("unit"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Unit = null)
    {
        [JsonIgnore] public string UnitLabel => Unit ?? "%";
    }

    public record ProductWebsiteImportSupplementDto(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("category")] string Category,
        [property: JsonPropertyName("amount")] decimal? Amount,
        [property: JsonPropertyName("unitText")] string UnitText,
        [property: JsonPropertyName("notes")] string Notes
    );

    public record ProductWebsiteImportLabelDto(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("url")] string Url,
        [property: JsonPropertyName("isImage")] bool IsImage
    );

    public record ProductWebsiteImportMatchDto(
        [property: JsonPropertyName("productPubId")] Guid ProductPubId,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("scopeLabel")] string ScopeLabel,
        [property: JsonPropertyName("matchReason")] string MatchReason,
        [property: JsonPropertyName("identityVerified")] bool IdentityVerified,
        [property: JsonPropertyName("catalogue")] ProductMatchCatalogueDto? Catalogue = null
    )
    {
        public const string SameUploadedLabelImageReason = "Same uploaded label image";

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool SameUploadedLabelImage { get; init; }

        [JsonIgnore]
        public bool HasSameUploadedLabelImage => SameUploadedLabelImage || MatchReason == SameUploadedLabelImageReason;
    }

    public sealed record ProductMatchCatalogueDto(string CompanyName, decimal Pack, string? PackUnit, bool Active)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? LabelPackMatches { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool LabelPackAndNutrientsAgree { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool LabelNutrientsDiffer { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyDictionary<string, decimal>? NutrientsPercentByMass { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyDictionary<string, decimal>? NutrientsGramsPerLitre { get; init; }
    }

    public sealed record ProductResearchRequestDto(Guid IbuPubId, [Required, MaxLength(250)] string Name);

    public sealed record ProductSourceRateDto(string? SiteOrTarget, decimal? Minimum, decimal? Maximum, string Unit,
        string? SourceLocation, Guid? NumeratorUnitPubId = null, Guid? SurfaceUnitPubId = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? ConvertedAmount = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ConvertedUnit = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? PrintedMinimum = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? PrintedMaximum = null)
    {
        [JsonIgnore]
        public decimal? ExactAmount => TryGetExactPrintedRate(out var minimum, out var fraction)
            && (ConvertedAmount ?? (fraction is { HasTerminatingDecimal: false } ? (decimal?)null : minimum)) is > 0 and var amount
            && ProductCatalogueRate.IsSupported(amount)
            && NumeratorUnitPubId.GetValueOrDefault() != Guid.Empty && SurfaceUnitPubId.GetValueOrDefault() != Guid.Empty
            ? amount : null;

        [JsonIgnore]
        public string EntryUnit => ConvertedUnit ?? Unit;

        public bool TryGetExactPrintedRate(out decimal amount, out AgronomyQuantityNumber.FractionParts? fraction)
        {
            fraction = null;
            if (PrintedMinimum is null && PrintedMaximum is null)
            {
                amount = Minimum.GetValueOrDefault();
                return amount > 0m && Minimum == Maximum;
            }

            if (!ProductCatalogueRate.TryReadPrintedAmount(PrintedMinimum, out amount, out var lowFraction)
                || !ProductCatalogueRate.TryReadPrintedAmount(PrintedMaximum, out var maximum, out var highFraction)
                || amount != maximum)
                return false;
            fraction = lowFraction ?? highFraction;
            return lowFraction == highFraction
                || (lowFraction is null || highFraction is null) && fraction is { HasTerminatingDecimal: true };
        }

        public string DisplayPrintedRate(CultureInfo culture)
        {
            var hasPrintedBounds = PrintedMinimum is not null || PrintedMaximum is not null;
            var low = hasPrintedBounds ? PrintedMinimum : Minimum?.ToString(culture);
            var high = hasPrintedBounds ? PrintedMaximum : Maximum?.ToString(culture);
            if (low is null) return high is null ? "" : "≤" + high;
            if (high is null) return "≥" + low;
            return TryGetExactPrintedRate(out _, out _) ? low : $"{low}–{high}";
        }

        public bool KeepsOtherRate(decimal otherRate, Guid numerator, Guid surface)
            => otherRate == 0 || (NumeratorUnitPubId == numerator && SurfaceUnitPubId == surface);
    }

    public record ProductWebsiteImportPreviewDto(
        [property: JsonPropertyName("websiteUrl")] string WebsiteUrl,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("productTypePubId")] Guid? ProductTypePubId,
        [property: JsonPropertyName("productTypeName")] string? ProductTypeName,
        [property: JsonPropertyName("pack")] decimal? Pack,
        [property: JsonPropertyName("unitPackPubId")] Guid? UnitPackPubId,
        [property: JsonPropertyName("unitPackLabel")] string? UnitPackLabel,
        [property: JsonPropertyName("sdsName")] string? SdsName,
        [property: JsonPropertyName("sdsPath")] string? SdsPath,
        [property: JsonPropertyName("productImageUrl")] string? ProductImageUrl,
        [property: JsonPropertyName("nutrients")] List<ProductWebsiteImportNutrientDto> Nutrients,
        [property: JsonPropertyName("supplements")] List<ProductWebsiteImportSupplementDto> Supplements,
        [property: JsonPropertyName("labels")] List<ProductWebsiteImportLabelDto> Labels,
        [property: JsonPropertyName("sourceUrls")] List<string> SourceUrls,
        [property: JsonPropertyName("notes")] List<string> Notes,
        [property: JsonPropertyName("evidenceToken")] string? EvidenceToken = null,
        [property: JsonPropertyName("existingMatches")] IReadOnlyList<ProductWebsiteImportMatchDto>? ExistingMatches = null,
        [property: JsonPropertyName("uploadedPhotoSuitableForProductImage")] bool? UploadedPhotoSuitableForProductImage = null,
        [property: JsonPropertyName("uploadedPhotoPreview")] ProductImageImportPreviewDto? UploadedPhotoPreview = null,
        [property: JsonPropertyName("captureReviewToken")] string? CaptureReviewToken = null,
        [property: JsonPropertyName("sourceRates")] IReadOnlyList<ProductSourceRateDto>? SourceRates = null,
        [property: JsonPropertyName("nutrientDeclarations"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<ProductWebsiteImportNutrientDto>? NutrientDeclarations = null)
    {
        [JsonPropertyName("suggestedHandling"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ProductHandlingDto? SuggestedHandling { get; init; }

        [JsonPropertyName("suggestedDensityKgPerL"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public decimal? SuggestedDensityKgPerL { get; init; }

        public ProductHandlingDto? ApplySuggestedHandling(ProductHandlingDto? current)
        {
            var handling = current ?? new ProductHandlingDto();
            var suggested = SuggestedHandling is { } proposed && proposed.IsValid() ? proposed : new ProductHandlingDto();
            var form = suggested.PhysicalForm == ProductPhysicalForm.Unspecified
                ? ProductHandling.LegacyForm(ProductTypeName) : suggested.PhysicalForm;
            var result = handling with {
                PhysicalForm = handling.PhysicalForm == ProductPhysicalForm.Unspecified ? form : handling.PhysicalForm,
                ApplicationMethod = handling.ApplicationMethod == ProductApplicationMethod.Unspecified ? suggested.ApplicationMethod : handling.ApplicationMethod
            };
            return result == handling ? current : result;
        }

        // The legacy list is percentage-by-mass only. Older clients can safely ignore the explicit declarations.
        [JsonIgnore] public IReadOnlyList<ProductWebsiteImportNutrientDto> NutrientRows
            => NutrientDeclarations is { Count: > 0 } ? [.. Nutrients, .. NutrientDeclarations] : Nutrients;

        public ProductWebsiteImportPreviewDto WithNutrientRows(IEnumerable<ProductWebsiteImportNutrientDto> rows)
        {
            var legacy = new List<ProductWebsiteImportNutrientDto>();
            var declarations = new List<ProductWebsiteImportNutrientDto>();
            foreach (var row in rows)
                (row.Unit is null ? legacy : declarations).Add(row);
            return this with { Nutrients = legacy, NutrientDeclarations = declarations.Count == 0 ? null : declarations };
        }
    }

    #endregion

    #region Product Types

    public record ProductTypeDto(
        [property: JsonPropertyName("publicId")] Guid PubId,
        [property: JsonPropertyName("productTypeActive")] bool IsActive,
        [property: JsonPropertyName("productTypeName")][MaxLength(45)] string Name
    );

    public record ProductTypeCreateDto(
        [property: JsonPropertyName("productTypeName")][MaxLength(45)] string Name
    );

    public record ProductTypeUpdateDto(
        [property: JsonPropertyName("publicId")] Guid PubId,
        [property: JsonPropertyName("productTypeActive")] bool IsActive,
        [property: JsonPropertyName("productTypeName")][MaxLength(45)] string Name
    );

    #endregion
}
