using System.Text.RegularExpressions;
using AmsRecords.ApplicationPlanner;
using Ams.Shared.Assistant;

namespace AmsRecords.Assistant;

public static class AssistantSiteVisitCommand
{
    public const string EnglishTitle = "Site visit";
    public const string GermanTitle = "Platzbegehung";
    const string CourseName = """(?:"[^"\r\n?!;]{1,100}"|“[^”\r\n?!;]{1,100}”|„[^“”\r\n?!;]{1,100}[“”]|[\p{L}\p{N}][^"“”„\r\n?!;]{0,99}?)""";
    public const string Pattern = @"^\s*(?:(?:please\s+)?(?:record|log)\s+(?:my|a|the)\s+(?:site|course)\s+visit(?:\s+(?:now|today))?"
        + @"|(?<german>(?:bitte\s+)?(?:erfasse|protokolliere)\s+(?:meine|die|eine)\s+platzbegehung(?:\s+(?:jetzt|heute))?))"
        + @"(?:\s+(?:at(?:\s+(?:course|the\s+course))?|auf\s+der\s+anlage|auf\s+dem\s+platz)\s+(?<course>"
        + CourseName + @")(?:\s+(?:now|today|jetzt|heute))?)?"
        + @"(?:[.;,]?\s+(?:note|notiz)\s*:\s*(?<note>[^\r\n]{1,2000}))?\s*[.!]?\s*$";
    static readonly Regex Instruction = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    const string Priority = @"what\s+should\s+(?:i|we)\s+(?:inspect|check|look\s+at)\s+first";
    const string PriorityScope = @"\s+(?:on\s+the\s+greens|(?:during|on)\s+my\s+(?:next\s+)?(?:site|course)\s+visit)";
    const string Changes = @"what(?:\s+(?:has\s+)?|['’]s\s+)changed";
    const string Greens = @"\s+on\s+the\s+greens";
    const string SinceVisit = @"\s+since\s+my\s+last\s+(?:(?:site|course)\s+)?visit";
    const string EnglishJoin = @"(?:\s*[,.;?]\s*|\s+)(?:and\s+)?";
    const string GermanPriority = @"was\s+soll\s+ich(?:\s+auf\s+den\s+grüns)?\s+zuerst\s+(?:prüfen|kontrollieren)";
    const string GermanGreensPriority = @"was\s+soll\s+ich\s+auf\s+den\s+grüns\s+zuerst\s+(?:prüfen|kontrollieren)";
    const string GermanChanges = @"was\s+hat\s+sich\s+seit\s+meiner\s+letzten\s+platzbegehung";
    const string GermanGreens = @"\s+auf\s+den\s+grüns";
    const string GermanChanged = @"\s+geändert";
    const string GermanJoin = @"(?:\s*[,.;?]\s*|\s+)(?:und\s+)?";
    // Both clauses are bounded so an unrelated instruction cannot turn into a read-only brief.
    const string ChangesSinceVisit = Changes + "(?:" + Greens + ")?" + SinceVisit;
    const string GermanChangesSinceVisit = GermanChanges + "(?:" + GermanGreens + ")?" + GermanChanged;
    const string ScopedPriority = Priority + "(?:" + PriorityScope + ")?";
    const string InspectionQuestion = "(?:" + Priority + PriorityScope + "|" + ChangesSinceVisit
        + "|" + ChangesSinceVisit + EnglishJoin + ScopedPriority + "|" + ScopedPriority + EnglishJoin + ChangesSinceVisit + ")";
    const string GermanInspectionQuestion = "(?:" + GermanGreensPriority + "|" + GermanChangesSinceVisit
        + "|" + GermanChangesSinceVisit + GermanJoin + GermanPriority + "|" + GermanPriority + GermanJoin + GermanChangesSinceVisit + ")";
    static readonly Regex PriorityQuestion = new(@"^\s*(?:" + Priority + "|" + GermanPriority + @")\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    const string LatestVisitQuestion = @"(?:when\s+was\s+my\s+(?:last|latest)\s+(?:recorded\s+)?(?:site|course)\s+visit"
        + @"|wann\s+war\s+meine\s+letzte\s+(?:aufgezeichnete\s+)?platzbegehung)";
    const string LatestVisitCourseReply = @"(?:for\s+my\s+last\s+site\s+visit\s*,?\s+course\s*[:=]?"
        + @"|für\s+meine\s+letzte\s+platzbegehung\s*,?\s+anlage\s*[:=]?)";
    static readonly Regex LatestVisitPrefix = new(@"^\s*(?:" + LatestVisitQuestion + @"\b|" + LatestVisitCourseReply + ")",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    public const string NamedBriefPattern = @"^\s*(?:(?:(?:can|could|would)\s+you\s+)?(?:please\s+)?prepare\s+(?:my|the)\s+site\s+visit(?:\s+brief)?\s+for"
        + @"|(?:bitte\s+)?(?:bereite\s+(?:meine|die)\s+platzbegehung\s+für|platzbegehung\s+vorbereiten\s+für)"
        + @"|for\s+(?:my|that)\s+site\s+visit(?:\s+brief)?\s*,?\s+course\s*[:=]?"
        + @"|für\s+(?:meine|die|diese)\s+platzbegehung\s*,?\s+anlage\s*[:=]?"
        + @"|" + InspectionQuestion + @"\s+(?:on|at)\s+(?:the\s+)?course"
        + @"|" + LatestVisitQuestion + @"\s+(?:(?:at|on)(?:\s+(?:the\s+)?course)?|auf\s+der\s+anlage)"
        + @"|" + LatestVisitCourseReply
        + @"|" + GermanInspectionQuestion + @"\s+auf\s+der\s+anlage)\s+(?<course>"
        + CourseName + @")(?:\s+vor)?\s*[.!?]?\s*$";
    static readonly Regex NamedBrief = new(NamedBriefPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    public const string SelectedBriefPattern = @"^\s*(?:(?:(?:can|could|would)\s+you\s+)?(?:please\s+)?prepare\s+(?:my|the)\s+site\s+visit(?:\s+brief)?"
        + @"|(?:bitte\s+)?(?:platzbegehung\s+vorbereiten|bereite\s+(?:meine|die)\s+platzbegehung\s+vor)"
        + @"|for\s+(?:my|that)\s+site\s+visit(?:\s+brief)?\s*,?\s+use\s+this\s+course"
        + @"|für\s+(?:meine|die|diese)\s+platzbegehung\s*,?\s+(?:verwende|nutze)\s+diese\s+anlage"
        + @"|" + InspectionQuestion + @"|" + GermanInspectionQuestion + @"|" + LatestVisitQuestion + @")\s*[.!?]*\s*$";
    static readonly Regex SelectedBrief = new(SelectedBriefPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    public const string BriefChoicePattern = @"^\s*(?:(?:use|choose)\s+(?:site|course)\s+visit\s+option|(?:wähle|verwende)\s+(?:platzbegehungsoption|option\s+für\s+die\s+platzbegehung))\s+(?<number>[1-6]|one|two|three|four|five|six|eins|zwei|drei|vier|fünf|sechs)\s*[.!?]?\s*$";
    static readonly Regex BriefChoice = new(BriefChoicePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    public const string ShortBriefChoicePattern = AssistantSeasonBaseCommand.NumberedChoice;
    static readonly Regex ShortBriefChoice = new(ShortBriefChoicePattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    public const int AllInspectionPriorities = 0;
    public const string InspectionDiaryPattern = @"^\s*(?:(?:(?:can|could|would)\s+you\s+)?(?:please\s+)?(?:add|save|draft)\s+"
        + @"(?:(?<allEnglish>all)\s+(?:the\s+)?inspection\s+priorities|(?:inspection\s+)?priority\s+(?<english>[1-3]|one|two|three))"
        + @"\s+(?:to|in|for)\s+(?:(?:the|my)\s+)?(?:field\s+)?diary"
        + @"|(?:bitte\s+)?(?:speichere|übernimm)\s+(?:(?<allGerman>alle)\s+(?:prüf)?prioritäten|(?:prüf)?priorität\s+(?<german>[1-3]|eins|zwei|drei))"
        + @"\s+(?:im|ins|fürs)\s+(?:feld)?tagebuch)(?:\s+(?<selectedCourse>for\s+this\s+course|für\s+diese\s+anlage))?\s*[.!?]?\s*$";
    static readonly Regex InspectionDiary = new(InspectionDiaryPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex BriefCourseReply = new(@"^\s*(?:for\s+(?:my|that)\s+site\s+visit|für\s+(?:meine|die|diese)\s+platzbegehung)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool IsBriefRequest(string question, bool allowShortChoice = false)
        => question.Length <= 250 && question.IndexOfAny(['\r', '\n']) < 0
            && (SelectedBrief.IsMatch(question) || ReadBriefCourse(question) is not null || ReadBriefChoice(question, allowShortChoice).HasValue);

    public static bool ReferencesPendingBrief(string question, bool allowShortChoice = false)
        => question.Length <= 250 && (ReadBriefChoice(question, allowShortChoice).HasValue || BriefCourseReply.IsMatch(question));

    public static int? ReadBriefChoice(string question, bool allowShortChoice = false)
    {
        if (question.Length > 80 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        if (BriefChoice.Match(question) is { Success: true } explicitChoice)
            return int.TryParse(explicitChoice.Groups["number"].Value, out var number) ? number
                : AssistantSpokenNumbers.ReadCardinal(explicitChoice.Groups["number"].Value);
        return allowShortChoice && ShortBriefChoice.Match(question.Trim()) is { Success: true } shortChoice
            ? AssistantSeasonBaseCommand.ReadChoicePosition(shortChoice) : null;
    }

    public readonly record struct InspectionDiarySelection(int Priority, bool ForSelectedCourse);

    public static InspectionDiarySelection? ReadInspectionDiarySelection(string question)
    {
        if (question.Length > 120 || question.IndexOfAny(['\r', '\n']) >= 0
            || InspectionDiary.Match(question) is not { Success: true } match) return null;
        var forSelectedCourse = match.Groups["selectedCourse"].Success;
        if (match.Groups["allEnglish"].Success || match.Groups["allGerman"].Success)
            return new(AllInspectionPriorities, forSelectedCourse);
        var choice = match.Groups["english"].Success ? match.Groups["english"].Value : match.Groups["german"].Value;
        var priority = int.TryParse(choice, out var number) ? number : AssistantSpokenNumbers.ReadCardinal(choice);
        return priority is { } rank ? new(rank, forSelectedCourse) : null;
    }

    public static bool LeadsWithInspectionPriorities(string question)
        => IsBriefRequest(question) && PriorityQuestion.IsMatch(question);

    public static bool AsksForLatestVisit(string question)
        => IsBriefRequest(question) && LatestVisitPrefix.IsMatch(question);

    public static string? ReadBriefCourse(string question)
    {
        if (question.Length > 250 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var course = NamedBrief.Match(question).Groups["course"].Value.Trim('"', '“', '”', '„').Trim();
        return course.Length > 0 ? course : null;
    }

    public static (string Title, string? Note, string? Course)? Read(string question)
    {
        if (question.Length > 2100 || question.IndexOfAny(['\r', '\n']) >= 0) return null;
        var match = Instruction.Match(question);
        if (!match.Success) return null;
        var note = match.Groups["note"].Value.Trim();
        var course = match.Groups["course"].Value.Trim('"', '“', '”', '„').Trim();
        return (match.Groups["german"].Success ? GermanTitle : EnglishTitle,
            note.Length > 0 ? note : null, course.Length > 0 ? course : null);
    }
}
