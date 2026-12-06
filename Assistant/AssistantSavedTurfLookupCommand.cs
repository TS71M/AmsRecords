using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.Assistant;

public static class AssistantSavedTurfLookupCommand
{
    const string CourseName = """(?:"[^"\r\n?!;]{1,100}"|“[^”\r\n?!;]{1,100}”|„[^“”\r\n?!;]{1,100}[“”]|[\p{L}\p{N}][^"\r\n?!;]{0,99}?)""";
    const string Day = @"(?:(?:on|am)\s+(?:[0-9]{4}-[0-9]{2}-[0-9]{2}|[0-9]{1,2}\.[0-9]{1,2}\.[0-9]{4})|today|yesterday|heute|gestern)";
    const string HoleNumber = @"[1-9][0-9]{0,2}|" + AssistantSpokenNumbers.CardinalPhrasePattern;
    const string CourseIntroducer = @"(?:at(?:\s+(?:the\s+)?(?:golf\s+)?course)?|am\s+(?:golf)?platz|auf\s+der\s+anlage)";
    const string EnglishLatest = @"(?:what\s+(?:is|was)|show(?:\s+me)?)\s+(?:(?:the|my|our)\s+)?(?:latest|last)\s+saved\s+";
    const string GermanLatest = @"(?:wie\s+lautet|zeige(?:\s+mir)?)\s+";
    const string GreenTarget = "(?:" + EnglishLatest
        + AssistantMeasurementContinuationCommand.GreenSpeedEnglishLabel + @"\s+(?:on|for)\s+(?:green|hole)|" + GermanLatest
        + @"(?:der|den)\s+(?:letzte|neueste)n?\s+gespeicherten?\s+"
        + AssistantMeasurementContinuationCommand.GreenSpeedGermanLabel + @"\s+(?:auf|für)\s+(?:grün|loch))"
        + @"\s+(?<hole>" + HoleNumber + ")";
    const string CuttingTarget = "(?:" + EnglishLatest + @"cutting[ -]height\s+(?:for|on)|"
        + GermanLatest + @"die\s+(?:letzte|neueste)\s+gespeicherte\s+schnitthöhe\s+(?:für|auf))\s+(?<area>" + CourseName + ")";
    const string LookupPattern = @"^\s*(?:" + GreenTarget + "|" + CuttingTarget + ")"
        + @"(?:\s+(?<dayBeforeCourse>" + Day + "))?"
        + @"(?:\s+" + CourseIntroducer + @"\s+(?<lookupCourse>"
        + CourseName + @")(?:\s+(?<dayAfterCourse>" + Day + @"))?)?\s*[?.!]?\s*$";
    const string NaturalGreenTarget = @"(?:how\s+fast\s+was\s+(?:the\s+)?green"
        + @"|wie\s+schnell\s+(?:war|lief)\s+(?:das\s+)?grün)\s+(?<naturalHole>" + HoleNumber + ")";
    const string NaturalCuttingTarget = @"how\s+(?:high|low)\s+did\s+we\s+(?:mow|cut)\s+(?:(?:the|our)\s+)?(?<mownArea>"
        + AssistantMeasurementContinuationCommand.CuttingHeightAreaName + ")"
        + @"|wie\s+(?:hoch|tief)\s+haben\s+wir\s+(?:(?:die|unsere)\s+)?(?<mownAreaGerman>"
        + AssistantMeasurementContinuationCommand.CuttingHeightAreaName + @")(?:\s+(?<mownDayGerman>" + Day + @"))?\s+(?:gemäht|geschnitten)";
    const string NaturalLookupPattern = @"^\s*(?![^?!;]*\b(?:and\s+(?:how|what|why)|und\s+(?:wie|was|warum)|compared\s+(?:with|to)|im\s+vergleich\s+zu)\b)"
        + "(?:" + NaturalGreenTarget + "|" + NaturalCuttingTarget + ")"
        + @"(?:\s+(?<naturalDayBefore>" + Day + @"))?(?:\s+" + CourseIntroducer
        + @"\s+(?<naturalCourse>" + CourseName + @")(?:\s+(?<naturalDayAfter>" + Day + @"))?)?\s*[?.!]?\s*$";
    const string CourseReplyPattern =
        @"^\s*(?:for\s+that\s+saved\s+(?:stimp\s+reading|(?<cuttingReply>cutting\s+height))[, :]\s*(?:use\s+course\s+(?<replyCourse>"
        + CourseName + @")|use\s+this\s+course)"
        + @"|für\s+(?:diesen\s+gespeicherten\s+stimpwert|(?<cuttingReplyGerman>diese\s+gespeicherte\s+schnitthöhe))[, :]\s*(?:anlage\s+(?<replyCourseGerman>"
        + CourseName + @")\s+verwenden|diese\s+anlage\s+verwenden))\s*[?.!]?\s*$";
    const string AttachmentReference = @"\b(?:(?:attached|uploaded)\s+(?:photo|image|picture|pdf|file|label)"
        + @"|(?:from|in|on)\s+(?:the|this)\s+(?:photo|image|picture|pdf|file|attachment|label)"
        + @"|angehängt(?:e|en|es)\s+(?:foto|bild|datei|etikett)|aus\s+(?:dem|der|diesem|dieser)\s+(?:foto|bild|pdf|datei|anhang))\b";
    public const string TextOnlyPattern = @"^(?![\s\S]*[\r\n])(?![\s\S]*" + AttachmentReference + ")(?:"
        + LookupPattern + "|" + NaturalLookupPattern + "|" + CourseReplyPattern + ")";

    static readonly Regex Command = new(TextOnlyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));
    public sealed record Lookup(int? Hole, string? Area, string? Course, string? Day)
    {
        public bool IsCuttingHeight => Area is not null;
        public bool AllowAreaAlias { get; init; }
    }
    public sealed record CourseReply(string? Course, bool IsCuttingHeight);

    public static bool IsRequest(string text) => Command.IsMatch(text);

    public static (Lookup? Reading, CourseReply? Reply) Read(string text)
    {
        var match = Command.Match(text);
        if (!match.Success) return default;
        var mownAreaGroup = match.Groups["mownArea"].Success ? match.Groups["mownArea"] : match.Groups["mownAreaGerman"];
        var mownArea = ReadName(mownAreaGroup);
        var natural = match.Groups["naturalHole"].Success || mownArea is not null;
        var hole = match.Groups[natural ? "naturalHole" : "hole"];
        var area = mownArea ?? ReadName(match.Groups["area"]);
        if (!hole.Success && area is null)
            return (null, new(ReadName(match.Groups["replyCourse"].Success ? match.Groups["replyCourse"] : match.Groups["replyCourseGerman"]),
                match.Groups["cuttingReply"].Success || match.Groups["cuttingReplyGerman"].Success));
        var number = hole.Success ? int.TryParse(hole.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var digits)
            ? digits : AssistantSpokenNumbers.ReadCardinalPhrase(hole.Value) : null;
        if (hole.Success && number is not (>= 1 and <= 999) || area is { Length: 0 }) return default;
        var days = natural
            ? new[] { match.Groups["mownDayGerman"], match.Groups["naturalDayBefore"], match.Groups["naturalDayAfter"] }
            : new[] { match.Groups["dayBeforeCourse"], match.Groups["dayAfterCourse"] };
        var day = string.Join(" ", days.Where(group => group.Success).Select(group => group.Value));
        return (new(number, area, ReadName(match.Groups[natural ? "naturalCourse" : "lookupCourse"]), day.Length > 0 ? day : null)
            { AllowAreaAlias = mownArea is not null && mownAreaGroup.Value == mownArea }, null);
    }

    static string? ReadName(Group group) => group.Success ? group.Value.Trim().Trim('"', '“', '”', '„').Trim() : null;
}
