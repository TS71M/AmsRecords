using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public sealed record AssistantLabImportMetadataCommand(string Field, string Literal)
{
    static readonly Regex Instruction = new(
        @"\A(?:(?:please|bitte)\s+)?(?:(?:set|correct|change)\s+(?:the\s+)?(?<field>report date|report title|sample date|sample received date)\s+to|(?:setze|korrigiere|ändere)\s+(?:das\s+|den\s+)?(?<field>berichtsdatum|berichtstitel|probendatum|probeneingangsdatum)\s+auf)\s+(?<value>[^\r\n]+?)\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static AssistantLabImportMetadataCommand? Read(string question)
    {
        if (question.Length > 350 || question.Contains('?') || Instruction.Match(question.Trim()) is not { Success: true } match)
            return null;
        var field = match.Groups["field"].Value.ToLowerInvariant() switch {
            "report date" or "berichtsdatum" => "report-date",
            "report title" or "berichtstitel" => "report-title",
            "sample received date" or "probeneingangsdatum" => "received-date",
            _ => "sample-date"
        };
        var value = match.Groups["value"].Value.Trim().TrimEnd('.', '!').TrimEnd().Trim('"', '“', '”', '„', '«', '»', '\'', '‘', '’').Trim();
        return value.Length is > 0 and <= 250 ? new(field, value) : null;
    }

    public bool IsAvailable(bool water) => water || Field == "sample-date";
    public string ControlType => Field == "report-title" ? "text" : "date";
}
