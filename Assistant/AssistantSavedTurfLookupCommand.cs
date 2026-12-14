using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.Assistant;

public static class AssistantSavedTurfLookupCommand
{
    const string CourseName = """(?:"[^"\r\n?!;]{1,100}"|“[^”\r\n?!;]{1,100}”|„[^“”\r\n?!;]{1,100}[“”]|'[^'\r\n?!;]{1,100}'|‘[^’\r\n?!;]{1,100}’|[\p{L}\p{N}][^"\r\n?!;]{0,99}?)""";
    const string RelativeDay = "today|yesterday|heute|gestern";
    static readonly string CalendarDay = "(?:" + AssistantCalendarDates.DateLiteralPattern + @"|[0-9]{1,2}\.[0-9]{1,2}\.?(?![0-9.]))";
    static readonly string Day = @"(?:(?:on|am)\s+" + CalendarDay + "|" + RelativeDay + ")";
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
    const string ClippingLocation = @"(?:(?<clippingGreen>green|grün)\s+|(?:area|fläche)\s+(?<clippingArea>" + CourseName
        + @")\s+(?:on\s+hole|auf\s+loch)\s+)(?<clippingHole>" + HoleNumber + ")";
    const string ClippingTarget = "(?:" + EnglishLatest + @"clipping\s+volume\s+(?:for|on)|" + GermanLatest
        + @"das\s+(?:letzte|neueste)\s+gespeicherte\s+schnittgutvolumen\s+(?:für|auf))\s+" + ClippingLocation;
    static readonly string LookupPattern = @"^\s*(?:" + GreenTarget + "|" + CuttingTarget + "|" + ClippingTarget + ")"
        + @"(?:\s+(?<dayBeforeCourse>" + Day + "))?"
        + @"(?:\s+" + CourseIntroducer + @"\s+(?<lookupCourse>"
        + CourseName + @")(?:\s+(?<dayAfterCourse>" + Day + @"))?)?\s*[?.!]?\s*$";
    const string CompareGreenTarget = @"(?:(?:compare\s+(?:the\s+)?(?:latest|last)\s+two\s+saved\s+(?:stimp|green[ -]speed)\s+readings\s+(?:on|for)\s+(?:green|hole)"
        + @"|vergleiche\s+die\s+letzten\s+(?:zwei|beiden)\s+gespeicherten\s+stimpwerte\s+(?:auf|für)\s+(?:grün|loch))\s+(?<hole>" + HoleNumber + "))";
    const string CompareCuttingTarget = @"(?:compare\s+(?:the\s+)?(?:latest|last)\s+two\s+saved\s+cutting[ -]heights\s+(?:on|for)"
        + @"|vergleiche\s+die\s+letzten\s+(?:zwei|beiden)\s+gespeicherten\s+schnitthöhen\s+(?:auf|für))\s+(?<area>" + CourseName + ")";
    const string CompareClippingTarget = @"(?:compare\s+(?:the\s+)?(?:latest|last)\s+two\s+saved\s+(?:daily\s+)?clipping\s+yields\s+(?:on|for)"
        + @"|vergleiche\s+die\s+letzten\s+(?:zwei|beiden)\s+gespeicherten\s+schnittguterträge\s+(?:auf|für))\s+" + ClippingLocation;
    const string ComparisonLookupPattern = @"^\s*(?<compare>" + CompareGreenTarget + "|" + CompareCuttingTarget + "|" + CompareClippingTarget + ")"
        + @"(?:\s+" + CourseIntroducer + @"\s+(?<lookupCourse>" + CourseName + @"))?\s*[?.!]?\s*$";
    static readonly string ComparisonDay = @"(?:(?:on|am)\s+)?" + "(?:" + CalendarDay + "|" + RelativeDay + ")";
    public static string GreenComparisonDateReplyPattern { get; } =
        @"^[ \t]*(?:(?<explicit>comparison\s+date|vergleichsdatum|fecha\s+de\s+comparación|date\s+de\s+comparaison|data\s+da\s+comparação)"
        + @"\s*[:,]\s*)?(?<day>" + ComparisonDay + @")[.!]?[ \t]*$";
    static readonly Regex GreenComparisonDateAnswer = new(GreenComparisonDateReplyPattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    const string DatedGreenTarget = @"(?:compare\s+(?:the\s+)?saved\s+(?:stimp|green[ -]speed)\s+readings\s+(?:on|for)\s+(?:green|hole)"
        + @"|vergleiche\s+die\s+gespeicherten\s+stimpwerte\s+(?:auf|für)\s+(?:grün|loch))\s+(?<hole>" + HoleNumber + ")";
    const string DatedCuttingTarget = @"(?:compare\s+(?:the\s+)?saved\s+cutting[ -]heights?\s+(?:on|for)"
        + @"|vergleiche\s+die\s+gespeicherten\s+schnitthöhen\s+(?:auf|für))\s+(?<area>" + CourseName + ")";
    const string DatedClippingTarget = @"(?:compare\s+(?:the\s+)?saved\s+(?:daily\s+)?clipping\s+yields\s+(?:on|for)"
        + @"|vergleiche\s+die\s+gespeicherten\s+schnittguterträge\s+(?:auf|für))\s+" + ClippingLocation;
    static readonly string DatedComparisonPattern = @"^\s*(?:(?:please|bitte)\s+)?(?:" + DatedGreenTarget + "|" + DatedCuttingTarget + "|" + DatedClippingTarget + ")"
        + @"\s+(?<firstCompareDay>" + ComparisonDay + @")\s+(?:and|und|with|mit)\s+(?<secondCompareDay>" + ComparisonDay + ")"
        + @"(?:\s+" + CourseIntroducer + @"\s+(?<lookupCourse>" + CourseName + @"))?\s*[?.!]?\s*$";
    static readonly string CuttingAreaPairPattern = @"^\s*(?:(?:please|bitte)\s+)?" + DatedCuttingTarget
        + @"\s+(?:and|und|with|mit|versus|vs\.?)\s+(?<otherArea>" + CourseName + ")"
        + @"(?:\s+(?<dayBeforeCourse>" + Day + @"))?(?:\s+" + CourseIntroducer + @"\s+(?<lookupCourse>" + CourseName
        + @")(?:\s+(?<dayAfterCourse>" + Day + @"))?)?\s*[?.!]?\s*$";
    const string GreenPairComparisonStart = @"^\s*(?:(?:please|bitte)\s+)?(?<compareGreens>"
        + @"compare\s+(?:the\s+)?(?:saved\s+)?(?:stimp|green[ -]speeds?)(?:\s+readings)?\s+(?:on|for|between)\s+greens?"
        + @"|which\s+green\s+was\s+faster\s*[,]?\s+green"
        + @"|vergleiche\s+die\s+(?:gespeicherten\s+)?stimpwerte\s+(?:auf|für)\s+(?:grün|grüns)"
        + @"|welches\s+grün\s+war\s+schneller\s*[,]?\s+grün)\s+(?<hole>" + HoleNumber + ")";
    const string GreenPairJoin = @"\s+(?:and|or|with|versus|vs\.?|und|oder|mit)\s+";
    static readonly string GreenPairComparisonPattern = GreenPairComparisonStart + GreenPairJoin
        + @"(?:(?:green|grün)\s+)?(?<otherComparedHole>" + HoleNumber + ")"
        + @"(?:\s+(?<dayBeforeCourse>" + Day + @"))?(?:\s+" + CourseIntroducer + @"\s+(?<lookupCourse>" + CourseName
        + @")(?:\s+(?<dayAfterCourse>" + Day + @"))?)?\s*[?.!]?\s*$";
    static readonly string CrossCourseGreenPairPattern = GreenPairComparisonStart
        + @"\s+" + CourseIntroducer + @"\s+(?<lookupCourse>" + CourseName + ")" + GreenPairJoin
        + @"(?:green|grün)\s+(?<otherComparedHole>" + HoleNumber + @")\s+" + CourseIntroducer
        + @"\s+(?<otherCourse>" + CourseName + @")(?:\s+(?<dayAfterCourse>" + Day + @"))?\s*[?.!]?\s*$";
    const string NaturalGreenTarget = @"(?:how\s+fast\s+was\s+(?:the\s+)?green"
        + @"|wie\s+schnell\s+(?:war|lief)\s+(?:das\s+)?grün)\s+(?<naturalHole>" + HoleNumber + ")";
    const string NaturalGreenPairTarget = @"(?:how\s+fast\s+were\s+(?:(?:the|our)\s+)?greens"
        + @"|wie\s+schnell\s+(?:waren|liefen)\s+(?:die\s+)?grüns)\s+(?<naturalHole>" + HoleNumber + ")"
        + @"\s+(?:and|und)\s+(?:(?:green|grün)\s+)?(?<otherNaturalHole>" + HoleNumber + ")";
    static readonly string NaturalCuttingTarget = @"how\s+(?:high|low)\s+did\s+we\s+(?:mow|cut)\s+(?:(?:the|our)\s+)?(?<mownArea>"
        + AssistantMeasurementContinuationCommand.CuttingHeightAreaName + ")"
        + @"|wie\s+(?:hoch|tief)\s+haben\s+wir\s+(?:(?:die|unsere)\s+)?(?<mownAreaGerman>"
        + AssistantMeasurementContinuationCommand.CuttingHeightAreaName + @")(?:\s+(?<mownDayGerman>" + Day + @"))?\s+(?:gemäht|geschnitten)";
    const string NaturalClippingTarget = @"(?<naturalClipping>how\s+much\s+(?:clipping\s+volume|clippings)\s+did\s+we\s+collect\s+on)\s+" + ClippingLocation;
    static readonly string NaturalLookupPattern = @"^\s*(?![^?!;]*\b(?:and\s+(?:how|what|why)|und\s+(?:wie|was|warum)|compared\s+(?:with|to)|im\s+vergleich\s+zu)\b)"
        + "(?:" + NaturalGreenPairTarget + "|" + NaturalGreenTarget + "|" + NaturalCuttingTarget + "|" + NaturalClippingTarget + ")"
        + @"(?:\s+(?<naturalDayBefore>" + Day + @"))?(?:\s+" + CourseIntroducer
        + @"\s+(?<naturalCourse>" + CourseName + @")(?:\s+(?<naturalDayAfter>" + Day + @"))?)?\s*[?.!]?\s*$";
    const string CourseReplyPattern =
        @"^\s*(?:for\s+that\s+saved\s+(?:stimp\s+reading|(?<cuttingReply>cutting\s+height)|(?<clippingReply>clipping\s+volume))[, :]\s*(?:use\s+course\s+(?<replyCourse>"
        + CourseName + @")|use\s+this\s+course)"
        + @"|für\s+(?:diesen\s+gespeicherten\s+stimpwert|(?<cuttingReplyGerman>diese\s+gespeicherte\s+schnitthöhe)|(?<clippingReply>dieses\s+gespeicherte\s+schnittgutvolumen))[, :]\s*(?:anlage\s+(?<replyCourseGerman>"
        + CourseName + @")\s+verwenden|diese\s+anlage\s+verwenden))\s*[?.!]?\s*$";
    const string AttachmentReference = @"\b(?:(?:attached|uploaded)\s+(?:photo|image|picture|pdf|file|label)"
        + @"|(?:from|in|on)\s+(?:the|this)\s+(?:photo|image|picture|pdf|file|attachment|label)"
        + @"|angehängt(?:e|en|es)\s+(?:foto|bild|datei|etikett)|aus\s+(?:dem|der|diesem|dieser)\s+(?:foto|bild|pdf|datei|anhang))\b";
    const string CourseAnswerLead = @"(?:use\s+course\s+|course\s*:\s*|anlage\s*:\s*|verwende\s+(?:die\s+)?anlage\s+)";
    const string UseSelectedCourse = @"(?:use\s+this\s+course|diese\s+anlage\s+verwenden)";
    public const string YearReplyPattern = @"^\s*(?:(?<explicit>measurement\s+year|messjahr)\s*:\s*)?(?<year>"
        + AssistantCalendarDates.YearValuePattern + @")[.!]?\s*$";
    static readonly Regex YearAnswer = new(YearReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    const string CourseAnswerEnd = @"[ \t]*[.!]?[ \t]*$";
    const string CourseAnswerStart = @"^(?![\s\S]*[\r\n])(?![\s\S]*" + AttachmentReference + @")[ \t]*";
    public const string ExplicitShortCourseAnswerPattern = CourseAnswerStart + "(?:" + CourseAnswerLead + CourseName
        + "|" + UseSelectedCourse + ")" + CourseAnswerEnd;
    static readonly Regex ShortCourseAnswer = new(CourseAnswerStart + "(?:(?<selected>" + UseSelectedCourse
        + @")|(?:(?<explicit>" + CourseAnswerLead + @"))?(?<course>" + CourseName + "))" + CourseAnswerEnd,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly string CommandPattern = @"^(?![\s\S]*[\r\n])(?![\s\S]*" + AttachmentReference + ")(?:"
        + LookupPattern + "|" + ComparisonLookupPattern + "|" + DatedComparisonPattern + "|" + CuttingAreaPairPattern + "|"
        + CrossCourseGreenPairPattern + "|" + GreenPairComparisonPattern + "|" + NaturalLookupPattern + "|" + CourseReplyPattern + ")";
    public static readonly string TextOnlyPattern = Regex.Replace(CommandPattern, @"\(\?<\w+>", "(?:");

    static readonly Regex Command = new(CommandPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));
    public sealed record Lookup(int? Hole, string? Area, string? Course, string? Day)
    {
        public bool IsCuttingHeight => Area is not null && !IsClippingVolume;
        public bool IsClippingVolume { get; init; }
        public bool AllowAreaAlias { get; init; }
        public bool ComparePrevious { get; init; }
        public bool CompareGreens { get; init; }
        public int? OtherHole { get; init; }
        public string? OtherCourse { get; init; }
        public string? OtherArea { get; init; }
        public (string First, string Second)? ComparisonDates { get; init; }
    }
    public sealed record CourseReply(string? Course, bool IsCuttingHeight)
    {
        public bool IsClippingVolume { get; init; }
    }

    public static bool IsRequest(string text) => Command.IsMatch(text);

    public static bool IsExplicitShortCourseAnswer(string text) => text.Length <= 140
        && Regex.IsMatch(text, ExplicitShortCourseAnswerPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static (int? Year, bool Explicit)? ReadYearReply(string text)
    {
        if (text.Length > 90) return null;
        var match = YearAnswer.Match(text);
        return match.Success ? (AssistantCalendarDates.ReadYearValue(match.Groups["year"].Value), match.Groups["explicit"].Success) : null;
    }

    public static (string Day, bool Explicit)? ReadGreenComparisonDateReply(string text)
    {
        if (text.Length > 90 || text.Contains('\n') || text.Contains('\r')) return null;
        var match = GreenComparisonDateAnswer.Match(text);
        return match.Success ? (match.Groups["day"].Value, match.Groups["explicit"].Success) : null;
    }

    public static (string? Course, bool Explicit)? ReadShortCourseAnswer(string text)
    {
        if (text.Length > 140) return null;
        var match = ShortCourseAnswer.Match(text);
        if (!match.Success) return null;
        return match.Groups["selected"].Success ? (null, true) : (ReadName(match.Groups["course"]), match.Groups["explicit"].Success);
    }

    public static (Lookup? Reading, CourseReply? Reply) Read(string text)
    {
        var match = Command.Match(text);
        if (!match.Success) return default;
        var mownAreaGroup = match.Groups["mownArea"].Success ? match.Groups["mownArea"] : match.Groups["mownAreaGerman"];
        var mownArea = ReadName(mownAreaGroup);
        var clipping = match.Groups["clippingHole"].Success;
        var natural = match.Groups["naturalHole"].Success || mownArea is not null || match.Groups["naturalClipping"].Success;
        var hole = match.Groups[clipping ? "clippingHole" : natural ? "naturalHole" : "hole"];
        var area = mownArea ?? ReadName(match.Groups["area"])
            ?? ReadName(match.Groups["clippingArea"]) ?? ReadName(match.Groups["clippingGreen"]);
        if (!hole.Success && area is null)
            return (null, new(ReadName(match.Groups["replyCourse"].Success ? match.Groups["replyCourse"] : match.Groups["replyCourseGerman"]),
                match.Groups["cuttingReply"].Success || match.Groups["cuttingReplyGerman"].Success)
            { IsClippingVolume = match.Groups["clippingReply"].Success });
        var number = ReadHole(hole);
        var comparesGreens = match.Groups["compareGreens"].Success;
        var otherHole = match.Groups[comparesGreens ? "otherComparedHole" : "otherNaturalHole"];
        var otherNumber = ReadHole(otherHole);
        if (hole.Success && number is not (>= 1 and <= 999) || area is { Length: 0 }) return default;
        var otherCourse = ReadName(match.Groups["otherCourse"]);
        if (otherHole.Success && (otherNumber is not (>= 1 and <= 999) || otherCourse is null && otherNumber == number)) return default;
        var days = natural
            ? new[] { match.Groups["mownDayGerman"], match.Groups["naturalDayBefore"], match.Groups["naturalDayAfter"] }
            : new[] { match.Groups["dayBeforeCourse"], match.Groups["dayAfterCourse"] };
        var day = string.Join(" ", days.Where(group => group.Success).Select(group => group.Value));
        return (new(number, area, ReadName(match.Groups[natural ? "naturalCourse" : "lookupCourse"]), day.Length > 0 ? day : null)
            {
                IsClippingVolume = clipping, AllowAreaAlias = mownArea is not null && mownAreaGroup.Value == mownArea,
                ComparePrevious = match.Groups["compare"].Success,
                CompareGreens = comparesGreens,
                OtherHole = otherNumber,
                OtherCourse = otherCourse,
                OtherArea = ReadName(match.Groups["otherArea"]),
                ComparisonDates = match.Groups["firstCompareDay"] is { Success: true } first
                    ? (first.Value, match.Groups["secondCompareDay"].Value) : null
            }, null);
    }

    static int? ReadHole(Group hole) => hole.Success
        ? int.TryParse(hole.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var digits)
            ? digits : AssistantSpokenNumbers.ReadCardinalPhrase(hole.Value)
        : null;

    static string? ReadName(Group group)
    {
        if (!group.Success) return null;
        var value = group.Value.Trim();
        return value.Length >= 2 && (value[0], value[^1]) is ('"', '"') or ('“', '”') or ('„', '“') or ('„', '”') or ('\'', '\'') or ('‘', '’')
            ? value[1..^1].Trim()
            : value;
    }
}
