using Lib.Routing;
using System.Text.Json.Serialization;

namespace AmsRecords.Assistant;

public sealed record AssistantVoiceCorrectionDto(string? Heard, string? Corrected);

public sealed record AssistantProfileDto(Guid Version, string? Language, string? AnswerLength, string? UnitSystem,
    IReadOnlyList<AssistantVoiceCorrectionDto> VoiceCorrections)
{
    public const string Route = "/" + ApiControllers.SupportAssistant + "/profile";
    public const int MaximumCorrections = 20;
    public const int MaximumTermLength = 80;

    public static AssistantProfileDto Empty { get; } = new(Guid.Empty, null, null, null, []);
    public static IReadOnlyList<string> Languages { get; } = Array.AsReadOnly(new[] { "en", "de", "es", "fr", "pt" });
    public static IReadOnlyList<string> AnswerLengths { get; } = Array.AsReadOnly(new[] { "Concise", "Detailed" });
    public static IReadOnlyList<string> UnitSystems { get; } = Array.AsReadOnly(new[] { "Metric", "US customary", "Imperial" });

    [JsonIgnore]
    public bool HasPreferences => Language is not null || AnswerLength is not null || UnitSystem is not null || VoiceCorrections.Count > 0;
}
