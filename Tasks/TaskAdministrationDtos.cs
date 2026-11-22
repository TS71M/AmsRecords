using Lib.Utilities;
using UnitId = Lib.Enums.Units;

namespace AmsRecords.Tasks;

public static class TaskAdministrationDtos
{
    public sealed record ComparableTaskDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("code")] string Code,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("description")] string Description,
        [property: JsonPropertyName("active")] bool Active);

    public sealed record TaskDefinitionDto(
        [property: JsonPropertyName("pubId")] Guid PubId,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("description")] string Description,
        [property: JsonPropertyName("standardDurationMinutes")] int StandardDurationMinutes,
        [property: JsonPropertyName("active")] bool Active,
        [property: JsonPropertyName("comparableTaskPubId")] Guid? ComparableTaskPubId,
        [property: JsonPropertyName("comparableTaskCode")] string? ComparableTaskCode,
        [property: JsonPropertyName("comparableTaskName")] string? ComparableTaskName,
        [property: JsonPropertyName("hasLegacyFieldLink")] bool HasLegacyFieldLink);

    public sealed record TaskAdministrationWorkspaceDto(
        [property: JsonPropertyName("tasks")] IReadOnlyList<TaskDefinitionDto> Tasks,
        [property: JsonPropertyName("comparableTasks")] IReadOnlyList<ComparableTaskDto> ComparableTasks,
        [property: JsonPropertyName("mappedTaskCount")] int MappedTaskCount,
        [property: JsonPropertyName("unmappedTaskCount")] int UnmappedTaskCount);

    public sealed record TaskDefinitionPageDto(IReadOnlyList<TaskDefinitionDto> Tasks, bool HasMore, int? NextOffset,
        bool PagingLimitReached);

    public sealed class TaskDefinitionSaveDto
    {
        public const int MaximumDurationMinutes = 1435;
        public const int DurationStepMinutes = 15;
        public static bool IsDurationOnStep(int minutes) => minutes % DurationStepMinutes == 0;

        public static bool TryReadDuration(decimal? amount, UnitId unit, out int minutes)
        {
            minutes = 0;
            if (amount is null or < 0m
                || !AgronomyUnitCatalog.TryConvert(amount, unit, UnitId.duration_minute, out var converted)
                || converted is not { } canonical || canonical > MaximumDurationMinutes)
                return false;

            var wholeMinutes = decimal.Round(canonical);
            // A duration displayed in a larger unit can have a recurring decimal representation.
            var tolerance = unit == UnitId.duration_minute ? 0m : .000000001m;
            if (Math.Abs(canonical - wholeMinutes) > tolerance || !IsDurationOnStep((int)wholeMinutes))
                return false;

            minutes = (int)wholeMinutes;
            return true;
        }

        [JsonPropertyName("name"), Required, StringLength(250, MinimumLength = 1)]
        public string Name { get; set; } = "";

        [JsonPropertyName("description"), StringLength(1000)]
        public string Description { get; set; } = "";

        [JsonPropertyName("standardDurationMinutes"), Range(0, MaximumDurationMinutes)]
        public int StandardDurationMinutes { get; set; }

        [JsonPropertyName("active")]
        public bool Active { get; set; } = true;
    }

    public sealed class TaskMappingUpdateDto
    {
        [JsonPropertyName("comparableTaskPubId")]
        public Guid? ComparableTaskPubId { get; set; }
    }
}
