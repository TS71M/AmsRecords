using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.Assistant;

public sealed record AssistantSoilSampleAssignment(string Sample, string Surface)
{
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Instruction = new(
        @"\A\s*(?:(?:please|bitte)\s+)?(?:assign\s+(?:the\s+)?(?:soil\s+)?sample|(?<german>ordne\s+(?:die\s+)?(?:boden)?probe))\s+"
        + """(?<sample>"[^"\r\n]{1,150}"|“[^”\r\n]{1,150}”|„[^“”\r\n]{1,150}[“”]|[^\r\n;!?]{1,150}?)(?:\s+(?:to|der fläche|der|dem|zu)\s+(?<surface>[^\r\n;!?]{1,150}?))?\s*[.!]?\s*\z""",
        Options, TimeSpan.FromMilliseconds(100));
    static readonly Regex FollowUp = new(@"\A(?:for that soil sample|für diese bodenprobe)[\s,:–—-]+", Options);
    static readonly Regex SurfacePrefix = new(@"\A(?:(?:use|verwende)\s+)?(?:(?:surface|fläche)\s+)?", Options);
    static readonly Regex SpokenSurface = new($@"\A(?<kind>.+?)\s+(?<hole>{AssistantSpokenNumbers.CardinalPhrasePattern})\z", Options);

    public static bool IsShortInstruction(string question)
        => question.Length is > 0 and <= 350 && question.IndexOfAny(['?', '\r', '\n', ';']) < 0;

    public static AssistantSoilSampleAssignment? Read(string question)
    {
        if (!IsShortInstruction(question)) return null;
        Match match;
        try { match = Instruction.Match(question); }
        catch (RegexMatchTimeoutException) { return null; }
        if (!match.Success) return null;
        var sample = Label(match.Groups["sample"].Value);
        var surface = Label(match.Groups["surface"].Value);
        if (match.Groups["german"].Success && surface.EndsWith(" zu", StringComparison.OrdinalIgnoreCase))
            surface = Label(surface[..^3]);
        return new(sample, surface);
    }

    public static bool IsFollowUp(string question) => IsShortInstruction(question) && FollowUp.IsMatch(question.Trim());

    public static string ReadFollowUpSurface(string question)
        => IsShortInstruction(question) ? Label(SurfacePrefix.Replace(FollowUp.Replace(question.Trim(), "").TrimEnd('.', '!'), "")) : "";

    public static bool SameSample(string supplied, string printed) => string.Equals(supplied, printed.Trim(), StringComparison.OrdinalIgnoreCase);

    public static bool MatchesSurface(string supplied, Guid id, string name)
    {
        if (id == Guid.Empty || supplied.Length is 0 or > 150) return false;
        if (string.Equals(supplied, name.Trim(), StringComparison.OrdinalIgnoreCase) || Guid.TryParse(supplied, out var parsed) && id == parsed)
            return true;
        var spoken = SpokenSurface.Match(supplied);
        return spoken.Success && AssistantSpokenNumbers.ReadCardinalPhrase(spoken.Groups["hole"].Value) is > 0 and var number
            && string.Equals(name.Trim(), spoken.Groups["kind"].Value + " " + number.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase);
    }

    static string Label(string text) => text.Trim().Trim('"', '“', '”', '„').Trim();
}
