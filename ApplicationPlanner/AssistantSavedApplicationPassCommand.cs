using System.Text.RegularExpressions;
using AmsRecords.Assistant;

namespace AmsRecords.ApplicationPlanner;

public sealed record AssistantSavedApplicationPassCommand(string Product, DateOnly? Date, string? Zone)
{
    public AssistantApplicationPassCorrection? Correction { get; init; }
    public AssistantApplicationPassCorrection.MissingQuantityUnit? MissingUnit { get; init; }
    public bool InvalidCorrection { get; init; }
    public bool NeedsZone { get; init; }

    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    const string Quoted = "[\"“„](?<VALUE>[^\"“”„\r\n]{1,150})[\"“”]";
    const string CorrectionJoin = @"\s+(?:and\s+(?:set|change|correct)|und\s+(?:setze|ändere|korrigiere))\s+";
    const string UnquotedProduct = @"(?:(?!\s+(?:on|am)\s|\s+" + AssistantApplicationPassZone.Qualifier
        + "|" + CorrectionJoin + @")[^""“”„\r\n;!?]){1,150}?";
    static readonly Regex Instruction = new(@"^\s*(?:(?:please|bitte)\s+)?(?:open the (?:saved )?application pass for|öffne (?:die gespeicherte|die) anwendung für)\s+"
        + "(?:" + Quoted.Replace("VALUE", "product") + "|(?<product>" + UnquotedProduct + @"))(?:\s+(?:on|am)\s+(?<date>(?:(?!\s+"
        + AssistantApplicationPassZone.Qualifier + "|" + CorrectionJoin + @")[^\r\n;!?]){1,64}?))?"
        + @"(?:\s+(?<zoneClause>" + AssistantApplicationPassZone.Qualifier + "(?:(?!" + CorrectionJoin + @")[^\r\n;!?]){0,360}?))?"
        + @"(?:\s+(?:and|und)\s+(?<correction>(?:set|change|correct|setze|ändere|korrigiere)\s+[^\r\n]{1,1200}))?\s*[.!?]?\s*$", Options);
    static readonly Regex DateReply = new(@"^\s*(?:date|datum)(?:\s*[:,]\s*|\s+)(?<date>[^\r\n;!?]{1,64}?)\s*[.!]?\s*$", Options);
    static readonly Regex ZoneReply = new(@"^\s*(?:zone\s*:\s*|" + AssistantApplicationPassZone.Qualifier
        + @"\s+|zone\s+)(?<name>[^\r\n]{1,152})\z", Options);

    public static AssistantSavedApplicationPassCommand? Read(string text, string? culture)
    {
        if (text.Length > 1620 || text.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Instruction.Match(text);
        if (!match.Success || string.IsNullOrWhiteSpace(match.Groups["product"].Value)) return null;
        var zone = AssistantApplicationPassZone.Read(match.Groups["zoneClause"].Value);
        var command = new AssistantSavedApplicationPassCommand(match.Groups["product"].Value.Trim(),
            Day(match.Groups["date"].Value, culture), zone.Name)
        {
            NeedsZone = zone.Specified && string.IsNullOrWhiteSpace(zone.Name)
        };
        if (!match.Groups["correction"].Success) return command;
        var correction = AssistantApplicationPassCorrection.Read(match.Groups["correction"].Value, culture, out var missing);
        if (correction is { Date: null, AreaM2: null, CarrierLitres: null }) correction = null;
        return command with { Correction = correction, MissingUnit = missing, InvalidCorrection = correction is null && missing is null };
    }

    public static DateOnly? ReadDateReply(string text, string? culture)
        => text.Length <= 80 && DateReply.Match(text) is { Success: true } match ? Day(match.Groups["date"].Value, culture) : null;

    public AssistantSavedApplicationPassCommand? WithReply(string text, string? culture)
    {
        if (InvalidCorrection) return null;
        if (Date is null && ReadDateReply(text, culture) is { } day) return this with { Date = day };
        if (NeedsZone && text.Length <= 170 && ZoneReply.Match(text) is { Success: true } reply)
        {
            var zone = AssistantApplicationPassZone.Read("in zone " + reply.Groups["name"].Value);
            if (zone.Name is { Length: > 0 } name) return this with { Zone = name, NeedsZone = false };
        }
        if (MissingUnit is { } quantity)
        {
            if (AssistantApplicationPassCorrection.ReadReasonReply(text) is { } reason)
                return this with { MissingUnit = quantity with { Reason = reason } };
            if (AssistantApplicationPassCorrection.ReadUnitReply(text) is not { } unit) return null;
            return quantity.WithUnit(unit) is { } converted ? this with { Correction = converted, MissingUnit = null } : this;
        }
        if (Correction is { Reason: null } correction && AssistantApplicationPassCorrection.ReadReasonReply(text) is { } description)
            return this with { Correction = correction with { Reason = description } };
        return null;
    }

    static DateOnly? Day(string value, string? culture)
        => AssistantCalendarDates.ReadExactDate(value.Trim().TrimEnd('.'), culture) is { Year: >= 1900 and <= 2100 } day ? day : null;

    public FieldApplicationHistoryRowDto? FindUnique(Guid field, Guid? plan, FieldApplicationHistoryDto history)
        => Resolve(field, plan, history).Pass;

    public (FieldApplicationHistoryRowDto? Pass, bool NeedsZone) Resolve(Guid field, Guid? plan, FieldApplicationHistoryDto history)
    {
        if (InvalidCorrection || NeedsZone || Date is not { } day || history.FieldPubId != field || history.Year != day.Year
            || history.Page != 1 || history.Rows.Count != history.TotalCount || history.Rows.Any(row => row.Date != day)) return default;
        var matches = history.Rows.Where(row => row.IsCurrent && !row.IsVoided && row.PassPubId is { } pass && pass != Guid.Empty
                && (!plan.HasValue || row.PlanPubId == plan) && Product.Equals(row.ProductName.Trim(), StringComparison.OrdinalIgnoreCase)
                && (Zone is null || Zone.Equals(row.ZoneName.Trim(), StringComparison.OrdinalIgnoreCase)))
            .GroupBy(row => (row.PlanPubId, row.PassPubId)).ToArray();
        if (matches is [var group]) return (group.First(), false);
        return (null, Zone is null && matches.SelectMany(group => group.Select(row => row.ZoneName.Trim()))
            .Where(name => name.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Take(2).Count() == 2);
    }
}
