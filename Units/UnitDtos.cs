using Lib.Enums;
using Lib.Utilities;

namespace AmsRecords.Units;

public class UnitDtos
{
    public record UnitDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("unitShort")][MaxLength(10)] string UnitShort,
        [property: JsonPropertyName("unitName")][MaxLength(50)] string UnitName,
        [property: JsonPropertyName("isBase")] bool IsBase,
        [property: JsonPropertyName("conversionFactor")] decimal ConversionFactor,
        [property: JsonPropertyName("offSet")] decimal OffSet,
        [property: JsonPropertyName("precision")] int Precision,
        [property: JsonPropertyName("unitTypePubId")] Guid UnitTypePubId,
        [property: JsonPropertyName("unitTypeName")] string? UnitTypeName
        )
    {
        [JsonPropertyName("soilFamily")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public UnitTypes? SoilFamily { get; init; }

        [JsonIgnore]
        public AgronomyUnitDefinition? StandardSoilScale => SoilFamily is { } family
            ? LabResultDisplay.StandardSoilScale(UnitShort, family, ConversionFactor, OffSet)
            : ConversionFactor > 0m && OffSet == 0m ? LabResultDisplay.SoilSource(UnitShort, UnitTypeName) : null;

        [JsonPropertyName("soilCatalogueFactor")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public decimal? SoilCatalogueFactor => StandardSoilScale?.Factor;
    }

    public record UnitMiniDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("unitName")][MaxLength(50)] string UnitName
        );

    public record UnitCreateDto(
        [property: JsonPropertyName("unitShort")][MaxLength(10)] string UnitShort,
        [property: JsonPropertyName("unitName")][MaxLength(50)] string UnitName,
        [property: JsonPropertyName("isBase")] bool IsBase,
        [property: JsonPropertyName("conversionFactor")] decimal ConversionFactor,
        [property: JsonPropertyName("offSet")] decimal OffSet,
        [property: JsonPropertyName("precision")] int Precision,
        [property: JsonPropertyName("unitTypePubId")] Guid UnitTypePubId
       );

    public record UnitUpdateDto(
       [property: JsonPropertyName("pubId")] Guid PubId,
       [property: JsonPropertyName("unitShort")][MaxLength(10)] string UnitShort,
       [property: JsonPropertyName("unitName")][MaxLength(50)] string UnitName,
       [property: JsonPropertyName("isBase")] bool IsBase,
       [property: JsonPropertyName("conversionFactor")] decimal ConversionFactor,
       [property: JsonPropertyName("offSet")] decimal OffSet,
       [property: JsonPropertyName("precision")] int Precision,
       [property: JsonPropertyName("unitTypePubId")] Guid UnitTypePubId,
       [property: JsonPropertyName("unitTypeName")] string? UnitTypeName
       );
}
