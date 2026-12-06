using System.Globalization;
using System.Text.RegularExpressions;
using AmsRecords.ApplicationPlanner;

namespace AmsRecords.Assistant;

public static class AssistantFertilizerRevisionLink
{
    const string OverviewPath = "/Applications/ApplicationPlanner/Season";
    const string Id = @"[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}";
    public const string UrlPattern =
        $@"^{OverviewPath}\?fieldPubId=(?<field>{Id})&year=(?<year>[0-9]{{4}})&planPubId=(?<plan>{Id})&revisionPubId=(?<revision>{Id})$";
    public const string OpenCommandPattern = @"^[ \t]*(?:(?:please[ \t]+)?open[ \t]+(?:the[ \t]+)?(?:(?<first>first)[ \t]+plan|(?<second>second)[ \t]+plan|plan[ \t]+(?<number>one|two|1|2))[ \t]+from[ \t]+(?:the|that)[ \t]+(?:nitrogen[ \t]+|fertili[sz]er[ \t]+)?comparison"
        + @"|(?:bitte[ \t]+)?öffne[ \t]+(?:bitte[ \t]+)?(?:den[ \t]+(?:(?<firstGerman>ersten)|(?<secondGerman>zweiten))[ \t]+plan|plan[ \t]+(?<germanNumber>eins|zwei|1|2))[ \t]+aus[ \t]+(?:dem|diesem)[ \t]+(?:stickstoff|dünger)?vergleich)[ \t]*[.!]?[ \t]*$";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Overview = new(UrlPattern, Options);
    static readonly Regex OpenCommand = new(OpenCommandPattern, Options);

    public static int? ReadOpenPosition(string question)
    {
        if (question.Length > 180 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = OpenCommand.Match(question);
        if (!match.Success) return null;
        var number = match.Groups["number"].Value + match.Groups["germanNumber"].Value;
        return match.Groups["first"].Success || match.Groups["firstGerman"].Success
            || number.Equals("one", StringComparison.OrdinalIgnoreCase) || number.Equals("eins", StringComparison.OrdinalIgnoreCase)
            || number == "1" ? 1 : 2;
    }

    public static string Build(PlannerSeasonScopeDto scope)
        => FormattableString.Invariant($"{OverviewPath}?fieldPubId={scope.FieldPubId:D}&year={scope.Year}&planPubId={scope.PlanPubId:D}&revisionPubId={scope.RevisionPubId:D}");

    public static PlannerSeasonScopeDto? Read(string url)
    {
        if (url.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Overview.Match(url);
        if (!match.Success || !int.TryParse(match.Groups["year"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            || year is < 1900 or > 2100 || !ReadId("field", out var field) || !ReadId("plan", out var plan)
            || !ReadId("revision", out var revision)) return null;
        return new(field, year, plan, revision);

        bool ReadId(string name, out Guid value) => Guid.TryParseExact(match.Groups[name].Value, "D", out value) && value != Guid.Empty;
    }
}
