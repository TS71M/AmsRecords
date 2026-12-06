using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public sealed record AssistantLabImportMetadataCommand(string Field, string Literal)
{
    static readonly Regex Instruction = new(
        @"\A(?:(?:please|bitte)\s+)?(?:(?:set|correct|change)\s+(?:the\s+)?(?<field>report date|report title|sample date|sample received date)\s+to|(?:setze|korrigiere|ändere)\s+(?:das\s+|den\s+)?(?<field>berichtsdatum|berichtstitel|probendatum|probeneingangsdatum)\s+auf)\s+(?<value>[^\r\n]+?)\s*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex Separators = new(
        """
        "[^"\r\n]*"|“[^”\r\n]*”|„[^“”\r\n]*[“”]|‘[^’\r\n]*’|«[^»\r\n]*»|'[^'\r\n]*'|(?<split>\s*;\s*|,?\s+(?:and|und)\s+(?=(?:set|correct|change|setze|korrigiere|ändere)\s))
        """,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static IReadOnlyList<AssistantLabImportMetadataCommand>? ReadAll(string question)
    {
        if (question.Length is 0 or > 600 || question.Contains('?')) return null;
        var commands = new List<AssistantLabImportMetadataCommand>();
        var start = 0;
        foreach (Match token in Separators.Matches(question))
        {
            if (!token.Groups["split"].Success) continue;
            if (commands.Count == 3 || Read(question[start..token.Index]) is not { } command) return null;
            commands.Add(command);
            start = token.Index + token.Length;
        }
        if (Read(question[start..]) is not { } last) return null;
        commands.Add(last);
        return commands.Select(command => command.Field).Distinct().Count() == commands.Count ? commands : null;
    }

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
