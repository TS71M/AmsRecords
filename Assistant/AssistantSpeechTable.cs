using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantSpeechTable
{
    static readonly Regex Pipe = new(@"(?<!\\)(?:\\\\)*\|");
    static readonly Regex Alignment = new(@"\A:?-{3,}:?\z");

    public static bool IsHeader(string[] header, string[] alignment) => header.Length >= 2
        && !header.Any(string.IsNullOrWhiteSpace) && alignment.Length == header.Length
        && alignment.All(cell => Alignment.IsMatch(cell));

    public static string[] ReadCells(string line)
    {
        var text = line.Trim();
        var separators = Pipe.Matches(text);
        if (separators.Count == 0) return [];
        var cells = new List<string>();
        var start = 0;
        foreach (Match separator in separators)
        {
            var pipe = separator.Index + separator.Length - 1;
            if (pipe > 0) cells.Add(text[start..pipe].Trim().Replace(@"\|", "|"));
            start = pipe + 1;
        }
        if (start < text.Length) cells.Add(text[start..].Trim().Replace(@"\|", "|"));
        return cells.ToArray();
    }
}
