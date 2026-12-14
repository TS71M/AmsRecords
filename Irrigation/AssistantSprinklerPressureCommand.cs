using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;
using Lib.Enums;
using Lib.Utilities;
using static AmsRecords.Irrigation.IrrigationDtos;

namespace AmsRecords.Irrigation;

public sealed record AssistantSprinklerPressureCommand(string? Identifier, decimal PressureBar)
{
    const string PressureUnit = @"(?<unit>[\p{L}][\p{L}\d₂²./^'’ ]{0,49})";
    const string Quantity = @"(?<value>[0-9]{1,8}(?:[.,][0-9]{1,6})?|" + AssistantSpokenNumbers.CardinalPhrasePattern +
        @")(?:\s*" + PressureUnit + ")?";
    const string EnglishTarget = @"(?:\s+(?:of|for|at|on)\s+(?:this\s+sprinkler|sprinkler\s+(?<id>[^\r\n!?;]{1,80}?)))?";
    const string GermanTarget = @"(?:\s+(?:von|für|am|bei)\s+(?:diesen\s+regner|diesem\s+regner|regner\s+(?<id>[^\r\n!?;]{1,80}?)))?";
    const string EnglishEdit = @"(?:please\s+)?(?:set|change|correct|update)\s+(?:the\s+)?(?:measured\s+)?operating\s+pressure";
    const string EnglishReport = @"(?:(?:(?:i|we)\s+)?(?:just\s+)?measured\s+(?:the\s+)?|the\s+measured\s+)operating\s+pressure";
    const string GermanEdit = @"(?:bitte\s+)?(?:setze|ändere|korrigiere)\s+(?:bitte\s+)?(?:den\s+)?(?:gemessenen\s+)?betriebsdruck";
    const string GermanReport = @"der\s+(?:(?:gerade\s+)?gemessene\s+)betriebsdruck";
    public const string RequestLeadPattern = @"^\s*(?:" + EnglishEdit + "|" + EnglishReport + "|" + GermanEdit + "|" + GermanReport + @")\b";
    public const string TargetReplyLeadPattern = @"^\s*(?:use\s+sprinkler|(?:für|nimm)\s+regner)\s+";
    public const string SurfaceQualifierPattern = @"[ \t]+(?:on[ \t]+(?:the[ \t]+)?surface|auf[ \t]+(?:der[ \t]+)?teilfläche)[ \t]+"
        + """(?:["“„](?<quoted>[^"“”„\r\n]{1,120})["“”]|(?<plain>[^"“”„\r\n!?;]{1,120}?))[ \t]*[.!]?[ \t]*$""";
    public const string MissingTargetPrompt = "Which sprinkler did you measure? Reply with “Use sprinkler” and its exact identifier.";
    public const string DuplicateTargetPrompt = "Several saved sprinklers have that identifier. For pressure, reply “Use sprinkler” with the identifier and “on surface” followed by the exact surface name. You can also open the intended surface's inventory before replying.";
    public const string UnknownSurfacePrompt = "I could not match the surface to one record in this inventory. Reply with “Use sprinkler”, the identifier and “on surface” followed by the exact surface name.";
    public const string MissingUnitPrompt = "Which unit was the operating pressure measured in? Reply with the unit, such as psi or bar.";
    public const string UnitReferencePattern = @"^\s*(?:(?:operating\s+)?pressure\s+unit|druckeinheit)\s*:\s*";
    public const string UnitReplyPattern = @"^\s*(?:(?:use|in|the\s+unit\s+is|verwende|einheit\s+ist)\s+)?" + PressureUnit + @"\s*[.!]?\s*$";
    static readonly Regex Instruction = new(
        @"\A\s*(?:" + EnglishEdit + EnglishTarget + @"\s+to\s+" + Quantity +
        "|" + EnglishReport + EnglishTarget + @"\s+(?:was|is|at)\s+" + Quantity +
        "|" + GermanEdit + GermanTarget + @"\s+auf\s+" + Quantity +
        "|" + GermanReport + GermanTarget + @"\s+(?:war|ist|beträgt|betrug)\s+" + Quantity +
        @")\s*[.!]?\s*\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    static readonly Regex UnitReply = new(UnitReplyPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex UnitReference = new(UnitReferencePattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex SprinklerReply = new(
        @"\A\s*(?:(?:use|für|nimm)\s+)?(?:sprinkler|regner)\s+(?<id>[^\r\n!?;]{1,80}?)\s*[.!]?\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex SurfaceQualifier = new(SurfaceQualifierPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public sealed record PressureRequest(string? Identifier, decimal Amount, AgronomyUnitDefinition? Unit)
    {
        public string? Surface { get; init; }

        public AssistantSprinklerPressureCommand? Complete()
        {
            if (Unit is not { Type: UnitTypes.AirPressure } || Amount <= 0) return null;
            var pressureBar = AgronomyUnitCatalog.Convert(Amount, Unit.Id, SprinklerOperatingPressure.EditorUnit);
            return SprinklerOperatingPressure.IsValidStorageValue(SprinklerOperatingPressure.ToStorage(pressureBar))
                ? new(Identifier, pressureBar) : null;
        }
    }

    public static AgronomyUnitDefinition? ReadUnitReply(string question)
        => question.Length <= 60 && UnitReply.Match(question) is { Success: true } match
            ? FindUnit(match.Groups["unit"].Value.Trim()) : null;

    public static string? ReadUnitReference(string question)
        => question.Length <= 100 && UnitReference.Match(question) is { Success: true } match ? question[match.Length..].Trim() : null;

    public static string? ReadSprinklerReply(string question, IEnumerable<string> available)
    {
        if (question.Length > 100) return null;
        var bare = question.Trim().Trim('"', '“', '”').Trim();
        if (available.Contains(bare, StringComparer.OrdinalIgnoreCase)) return bare;
        if (SprinklerReply.Match(question) is { Success: true } match)
        {
            var identifier = match.Groups["id"].Value.Trim().Trim('"', '“', '”').Trim();
            return identifier.Length > 0 ? identifier : null;
        }
        bare = bare.TrimEnd('.', '!').TrimEnd();
        return available.Contains(bare, StringComparer.OrdinalIgnoreCase) ? bare : null;
    }

    public static PressureRequest? ReadRequest(string question)
    {
        if (question.Length > 350 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var (instruction, surface) = ReadSurfaceQualifier(question);
        if (surface is { Length: 0 }) return null;
        var match = Instruction.Match(AssistantSpokenNumbers.NormalizeDecimals(instruction));
        if (!match.Success) return null;
        var value = match.Groups["value"].Value;
        decimal? amount = decimal.TryParse(value.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var numeric)
            ? numeric : AssistantSpokenNumbers.ReadCardinalPhrase(value);
        if (amount is null or <= 0) return null;
        var id = match.Groups["id"];
        var identifier = id.Value.Trim().Trim('"', '“', '”').Trim();
        var unitText = match.Groups["unit"].Value.Trim();
        var unit = unitText.Length > 0 ? FindUnit(unitText) : null;
        return (id.Success && identifier.Length == 0) || (unitText.Length > 0 && unit is null)
            ? null : new(id.Success ? identifier : null, amount.Value, unit) { Surface = surface };
    }

    public static (string Instruction, string? Surface) ReadSurfaceQualifier(string question)
    {
        if (question.Length > 350 || SurfaceQualifier.Match(question) is not { Success: true } match)
            return (question, null);
        var name = match.Groups["quoted"].Success ? match.Groups["quoted"] : match.Groups["plain"];
        return (question[..match.Index], name.Value.Trim());
    }

    public static Guid? ResolveSurface(IEnumerable<SurfaceIrrigationInventoryDto> surfaces, string name)
        => surfaces.Where(surface => surface.SurfacePubId != Guid.Empty
                && string.Equals(surface.SurfaceName.Trim(), name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray()
                is [var match] ? match.SurfacePubId : null;

    static AgronomyUnitDefinition? FindUnit(string unit)
        => AgronomyUnitCatalog.Find(unit, UnitTypes.AirPressure)
            ?? AgronomyUnitCatalog.Find(unit.TrimEnd('.'), UnitTypes.AirPressure)
            ?? AgronomyUnitCatalog.All.SingleOrDefault(candidate => candidate.Type == UnitTypes.AirPressure
                && candidate.Name.Equals(unit, StringComparison.OrdinalIgnoreCase));

    public SurfaceSprinklerDto? Resolve(Guid surface, IEnumerable<SurfaceSprinklerDto> inventory, Guid? openRecord)
        => ResolveTarget(Identifier, surface, inventory, openRecord);

    public static SurfaceSprinklerDto? ResolveTarget(string? identifier, Guid surface, IEnumerable<SurfaceSprinklerDto> inventory, Guid? openRecord)
    {
        if (surface == Guid.Empty || identifier is null && openRecord is null) return null;
        var matches = inventory.Where(record => record.SurfacePubId == surface && record.Active && record.PubId != Guid.Empty
            && (identifier is null ? record.PubId == openRecord
                : string.Equals(record.Identifier.Trim(), identifier, StringComparison.OrdinalIgnoreCase))).Take(2).ToArray();
        return matches is [var match] && (!openRecord.HasValue || match.PubId == openRecord) ? match : null;
    }
}
