using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

public static class AssistantTurfMeasurementPairCommand
{
    const string Green = @"(?:green[ -]speed|stimp(?:meter|wert)?|grün(?:geschwindigkeit|schnelligkeit))";
    const string Height = @"(?:cutting[ -]height|schnitthöhe)";
    const string Join = @"(?:[ \t]*;[ \t]*|[ \t]+(?:and|und)[ \t]+)";
    public const string Pattern = @"^\s*(?:(?:record both measurements|erfasse beide messungen)[.:][ \t]*)?(?:"
        + @"(?<green>[^;!?\r\n]*?\b" + Green + @"\b[^;!?\r\n]*?)" + Join
        + @"(?<height>[^;!?\r\n]*?\b" + Height + @"\b[^;!?\r\n]*?)|"
        + @"(?<heightFirst>[^;!?\r\n]*?\b" + Height + @"\b[^;!?\r\n]*?)" + Join
        + @"(?<greenSecond>[^;!?\r\n]*?\b" + Green + @"\b[^;!?\r\n]*?))\s*$";
    public const string ReplyPattern = @"^\s*(?:review (?:the )?(?<choice>green speed|cutting height) from those measurements"
        + @"|prüfe (?:die )?(?<choiceGerman>grüngeschwindigkeit|schnitthöhe) aus diesen messungen"
        + @"|revisar la (?<choiceSpanish>velocidad del green|altura de corte) de esas mediciones"
        + @"|vérifier la (?<choiceFrench>vitesse de green|hauteur de coupe) de ces relevés"
        + @"|rever a (?<choicePortuguese>velocidade do green|altura de corte) dessas medições)[.!]?\s*$";
    public const string ShortReviewPattern = @"^\s*(?:(?:review|prüfe)\s+(?:(?:the|die)\s+)?)?"
        + @"(?<choice>green[ -]speed|cutting[ -]height|grün(?:geschwindigkeit|schnelligkeit)|schnitthöhe)"
        + @"(?:\s+(?:first|zuerst))?[.!]?\s*$";
    public const string CourseReplyPattern = @"^\s*(?:(?:for those measurements|für diese messungen)[, :]+"
        + @"(?:(?<selected>use this course|diese anlage verwenden)|(?:use course|verwende (?:den platz|die anlage))\s+(?<name>[^?!\r\n]{1,140}?))"
        + @"|(?<selected>para esas mediciones, usa este campo|pour ces mesures, utiliser ce parcours|para essas medições, usa este campo))[.!]?\s*$";
    public const string ReviewGreenSpeed = "Review green speed from those measurements";
    public const string ReviewCuttingHeight = "Review cutting height from those measurements";
    public const string UseSelectedCourse = "For those measurements, use this course";
    static readonly Regex Pair = new(Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex Reply = new(ReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex ShortReview = new(ShortReviewPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex CourseAnswer = new(CourseReplyPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public static (string GreenSpeed, string CuttingHeight)? Read(string question)
    {
        if (question.Length > 700 || Pair.Match(question) is not { Success: true } match) return null;
        var green = (match.Groups["green"].Value + match.Groups["greenSecond"].Value).Trim();
        var height = (match.Groups["height"].Value + match.Groups["heightFirst"].Value).Trim();
        return AssistantMeasurementContinuationCommand.IsTurfRecordingRequest(green)
            && AssistantMeasurementContinuationCommand.IsTurfRecordingRequest(height) ? (green, height) : null;
    }

    public static string? ReadReviewKind(string question)
    {
        if (question.Length > 100 || Reply.Match(question) is not { Success: true } match) return null;
        return ReviewKind(match.Groups["choice"].Value + match.Groups["choiceGerman"].Value
            + match.Groups["choiceSpanish"].Value + match.Groups["choiceFrench"].Value
            + match.Groups["choicePortuguese"].Value);
    }

    public static string? ReadShortReviewKind(string question)
        => question.Length <= 80 && ShortReview.Match(question) is { Success: true } match
            ? ReviewKind(match.Groups["choice"].Value) : null;

    static string ReviewKind(string choice) => choice.ToLowerInvariant() is "green speed" or "green-speed"
        or "grüngeschwindigkeit" or "grünschnelligkeit" or "velocidad del green" or "vitesse de green" or "velocidade do green"
        ? AssistantDraftKinds.GreenSpeed : AssistantDraftKinds.CuttingHeight;

    public static (string? Name, bool UseSelected)? ReadCourseReply(string question)
    {
        if (question.Length > 210 || CourseAnswer.Match(question) is not { Success: true } match)
            return null;
        if (match.Groups["selected"].Success) return (null, true);
        var name = match.Groups["name"].Value.Trim().Trim('"', '“', '”', '„').Trim();
        return name.Length > 0 && !name.Any(char.IsControl) ? (name, false) : null;
    }
}
