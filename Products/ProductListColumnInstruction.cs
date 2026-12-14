using System.Text.RegularExpressions;

namespace AmsRecords.Products;

public static class ProductListColumnInstruction
{
    public const string ColumnOrderPrefix = @"(?:nutrient columns|nährstoffspalten)[ \t]*:[ \t]*";
    public const string OrderPattern = @"^[ \t]*" + ColumnOrderPrefix + @"[^\r\n]+$";
    public const string SpokenOrderPattern = @"^[ \t]*(?:nutrient columns in order|nährstoffspalten der reihe nach)(?:[ \t]*[:,][ \t]*|[ \t]+)(?<columns>[^\r\n]+)$";
    const string ColumnName = @"(?:(?:nutrient[ \t]+)?column|(?:nährstoff)?spalte)";
    const string Column = ColumnName + @"[ \t]+";
    const string NumberedColumn = Column + @"(?:(?:number|nummer)[ \t]+)?(?<number>[0-9]{1,2}|\p{L}+(?:[- \t]+\p{L}+){0,3})";
    const string StatementLink = @"[ \t]+(?:is|ist|heißt)[ \t]+";
    const string PositionVerb = @"(?:(?:please[ \t]+)?(?:set|correct|change)|(?:bitte[ \t]+)?(?:setze|ändere|korrigiere))[ \t]+";
    const string Article = @"(?:(?:the|die)[ \t]+)?";
    const string Ordinal = @"[0-9]{1,2}(?:st|nd|rd|th|\.)|\p{L}+";
    public const string PositionClauseLead = Article + @"(?:(?:" + Ordinal + @")[ \t]+)?" + Column;
    public const string PositionPattern = @"^[ \t]*(?:(?:" + PositionVerb + @")?" + Article + NumberedColumn
        + @"[ \t]+(?:to|auf|zu|is|ist|heißt)[ \t]+(?<heading>[^|!?\r\n]{1,3600})|"
        + Article + "(?<ordinal>" + Ordinal + @")[ \t]+" + ColumnName
        + StatementLink + @"(?<ordinalHeading>[^|!?\r\n]{1,3600}))$";
    public const string SingleHeadingPattern = @"^(?:[a-z]{1,2}|P[2₂]O[5₅]|K[2₂]O|SO[3₃]|CaO|MgO|Na[2₂]O)(?:[ \t]*(?:%|\([ \t]*%[ \t]*\))|[ \t]+(?:percent|per[ \t]+cent|prozent))[.]?$";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    public static bool IsReply(string text)
    {
        var instruction = text.Trim();
        return Regex.IsMatch(instruction, OrderPattern, Options)
            || MatchSpokenOrder(instruction).Success || MatchPosition(instruction).Success || IsSingleHeading(instruction);
    }

    public static Match MatchSpokenOrder(string text) => Regex.Match(text.Trim(), SpokenOrderPattern, Options);
    public static Match MatchPosition(string text) => Regex.Match(text.Trim(), PositionPattern, Options);
    public static bool IsSingleHeading(string text) => Regex.IsMatch(text.Trim(), SingleHeadingPattern, Options);
}
