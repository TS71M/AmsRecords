using System.Globalization;
using System.Text.RegularExpressions;
using Ams.Shared.Assistant;

namespace AmsRecords.Assistant;

public static class AssistantCalendarDates
{
    const RegexOptions DateWords = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Dictionary<string, int> Months = NumberedDateWords([
        "january|januar", "february|februar", "march|märz|maerz", "april", "may|mai", "june|juni",
        "july|juli", "august", "september", "october|oktober", "november", "december|dezember"
    ]);
    public static string MonthNames { get; } = string.Join('|', Months.Keys);
    public static IEnumerable<string> NamesForMonth(int month)
        => Months.Where(entry => entry.Value == month).Select(entry => entry.Key);
    static readonly Dictionary<string, int> OrdinalDays = NumberedDateWords([
        "first|erste", "second|zweite", "third|dritte", "fourth|vierte", "fifth|fünfte", "sixth|sechste",
        "seventh|siebte", "eighth|achte", "ninth|neunte", "tenth|zehnte", "eleventh|elfte", "twelfth|zwölfte",
        "thirteenth|dreizehnte", "fourteenth|vierzehnte", "fifteenth|fünfzehnte", "sixteenth|sechzehnte",
        "seventeenth|siebzehnte", "eighteenth|achtzehnte", "nineteenth|neunzehnte", "twentieth|zwanzigste",
        "twenty first|einundzwanzigste", "twenty second|zweiundzwanzigste", "twenty third|dreiundzwanzigste",
        "twenty fourth|vierundzwanzigste", "twenty fifth|fünfundzwanzigste", "twenty sixth|sechsundzwanzigste",
        "twenty seventh|siebenundzwanzigste", "twenty eighth|achtundzwanzigste", "twenty ninth|neunundzwanzigste",
        "thirtieth|dreißigste", "thirty first|einunddreißigste"
    ]);
    static string OrdinalWordPattern(string word) => word.Replace(" ", "[- ]", StringComparison.Ordinal);
    static readonly string Day = @"[0-9]{1,2}(?:st|nd|rd|th)?|(?:"
        + string.Join('|', OrdinalDays.Keys.Select(OrdinalWordPattern))
        + @")(?:(?<=e)[nrs])?";
    internal static string NamedDayMonthPattern { get; } =
        $@"(?:(?:{MonthNames})\s+(?:the\s+)?(?:{Day})|(?:the\s+)?(?:{Day})\.?\s+(?:of\s+)?(?:{MonthNames}))";

    internal static string DayPattern(int day)
    {
        var digits = day.ToString(CultureInfo.InvariantCulture);
        var suffix = day is 11 or 12 or 13 ? "th" : (day % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
        var numeric = (day < 10 ? "0?" : "") + digits + "(?:" + suffix + ")?";
        var words = OrdinalDays.Where(entry => entry.Value == day).Select(entry =>
            OrdinalWordPattern(entry.Key) + (entry.Key.EndsWith('e') ? "[nrs]?" : ""));
        return "(?:" + numeric + "|" + string.Join('|', words) + ")";
    }
    const string SpokenYearPattern = @"(?:nineteen|twenty)[ \t]+oh[ \t]+(?:one|two|three|four|five|six|seven|eight|nine)|"
        + AssistantSpokenNumbers.CardinalPhrasePattern;
    public const string YearValuePattern = "(?:[0-9]{4}|" + SpokenYearPattern + ")";
    public const string YearReplyPattern = @"^\s*(?:(?:year|jahr|in|im jahr)\s+)?(?<year>" + YearValuePattern + @")[.!]?\s*$";
    public static readonly Regex NamedDate = CreateNamedDatePattern();
    static readonly Regex SpokenYearDate = new(
        $"(?<dayMonth>{NamedDate})[ \\t,]+(?<spokenYear>{SpokenYearPattern})(?![\\p{{L}}\\d_-]|[.,]\\d)",
        NamedDate.Options, TimeSpan.FromSeconds(1));

    public static string DateLiteralPattern { get; } =
        $@"(?:[0-9]{{4}}-[0-9]{{2}}-[0-9]{{2}}|[0-9]{{1,2}}\.[0-9]{{1,2}}\.[0-9]{{4}}"
        + $@"|(?:(?:{MonthNames})\s+(?:the\s+)?(?:{Day})|(?:{Day})\.?\s+(?:of\s+)?(?:{MonthNames}))"
        + $@"(?:(?:\s*,\s*|\s+)(?:[0-9]{{2,4}}|{SpokenYearPattern}))?)";

    public static string NormalizeSpokenYears(string text)
        => SpokenYearDate.Replace(text, match => !match.Groups["year"].Success
            && ReadSpokenYear(match.Groups["spokenYear"].Value) is { } year
            ? FormattableString.Invariant($"{match.Groups["dayMonth"].Value} {year:0000}") : match.Value);

    public static DateOnly? ReadExactDate(string text, string? culture)
    {
        var literal = text.Trim();
        if (literal.Length is < 1 or > 64) return null;
        literal = NormalizeSpokenYears(literal);
        if (TryParseFullDate(literal, culture, out var date)) return date;
        var named = NamedDate.Match(literal);
        return named.Success && named.Index == 0 && named.Length == literal.Length
            ? ReadNamedDates(literal).SingleOrDefault() : null;
    }

    internal static bool IsDateWithoutYear(string text)
    {
        var named = NamedDate.Match(text);
        return named.Success && named.Index == 0 && named.Length == text.Length && !named.Groups["year"].Success;
    }

    public static string? ReadDayAndMonth(string text, string? culture)
    {
        var literal = text.Trim();
        if (IsDateWithoutYear(literal))
            return ReadExactDate(literal + " 2000", culture).HasValue ? literal : null;
        return Regex.IsMatch(literal, @"\A[0-9]{1,2}\.[0-9]{1,2}\.?\z")
            && TryParseFullDate(literal.TrimEnd('.') + ".2000", culture, out var date)
            ? date.ToString("d MMMM", CultureInfo.InvariantCulture) : null;
    }

    public static bool TryParseFullDate(string literal, string? cultureName, out DateOnly date)
    {
        string[] formats = ["yyyy-MM-dd", "d.M.yyyy", "d MMMM yyyy", "d. MMMM yyyy", "MMMM d, yyyy", "MMMM d yyyy"];
        var culture = CultureInfo.InvariantCulture;
        try { if (!string.IsNullOrEmpty(cultureName)) culture = CultureInfo.GetCultureInfo(cultureName); }
        catch (CultureNotFoundException) { }
        return DateOnly.TryParseExact(literal, formats, culture, DateTimeStyles.None, out date)
            || DateOnly.TryParseExact(literal, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    static int? ReadSpokenYear(string words)
    {
        if (AssistantSpokenNumbers.ReadCardinalPhrase(words) is >= 1000 and <= 9999 and var exact) return exact;
        var split = Regex.Match(words, @"\A(?<century>nineteen|twenty)\s+(?<zero>oh\s+)?(?<remainder>.+)\z", DateWords);
        if (!split.Success || AssistantSpokenNumbers.ReadCardinalPhrase(split.Groups["remainder"].Value) is not { } remainder
            || (split.Groups["zero"].Success ? remainder is < 1 or > 9 : remainder is < 10 or > 99)) return null;
        return AssistantSpokenNumbers.ReadCardinal(split.Groups["century"].Value) * 100 + remainder;
    }

    public static int? ReadYearValue(string value)
        => value.Length == 4 && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            ? year : ReadSpokenYear(value);

    static Dictionary<string, int> NumberedDateWords(string[] words) => words
        .SelectMany((alternatives, index) => alternatives.Split('|').Select(word => (word, number: index + 1)))
        .ToDictionary(entry => entry.word, entry => entry.number, StringComparer.OrdinalIgnoreCase);

    static Regex CreateNamedDatePattern()
    {
        return new Regex($$"""
            (?<![\p{L}\d.])(?:
                (?<month>{{MonthNames}})\s+(?:the\s+)?(?<day>{{Day}})
                |(?<!\bgreen\s)(?<!\bhole\s)(?<!\bgrün\s)(?<!\bloch\s)(?<day>{{Day}})\.?\s+(?:of\s+)?(?<month>{{MonthNames}})
            )(?:(?:\s*,\s*|\s+)(?<year>\d{2,4}))?(?![\p{L}\d]|[.,]\d)
            """, DateWords | RegexOptions.IgnorePatternWhitespace);
    }

    public static (DateOnly Start, DateOnly End)? ReadMonth(string monthName, string yearText)
    {
        if (!Months.TryGetValue(monthName, out var month)
            || !int.TryParse(yearText, NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            || year is < 1 or > 9998) return null;
        return (new DateOnly(year, month, 1), new DateOnly(year, month, DateTime.DaysInMonth(year, month)));
    }

    public static IEnumerable<DateOnly?> ReadNamedDates(string text)
    {
        foreach (Match match in NamedDate.Matches(text))
        {
            var prefix = text[..match.Index];
            var year = match.Groups["year"];
            if (!year.Success && !string.IsNullOrWhiteSpace(prefix)
                && !Regex.IsMatch(prefix, @"\b(?:on|am|vom|den|dated)\s*$", DateWords)) continue;
            var day = match.Groups["day"].Value.Replace('-', ' ');
            var numericDay = Regex.Replace(day, @"(?<=\d)(?:st|nd|rd|th)$", "", DateWords);
            var dayNumber = int.TryParse(numericDay, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                ? number : OrdinalDays.GetValueOrDefault(day.TrimEnd('n', 'N', 'r', 'R', 's', 'S'));
            var month = Months[match.Groups["month"].Value];
            yield return year.Length == 4 && !Regex.IsMatch(prefix, @"\b(?:around|about|approximately|ungefähr|etwa)\s*$", DateWords)
                && DateOnly.TryParseExact(FormattableString.Invariant($"{year.Value}-{month:00}-{dayNumber:00}"),
                    "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
        }
    }
}
