using System.Text.RegularExpressions;

namespace AmsRecords.Products;

public static class ProductListColumnInstruction
{
    public const string ColumnOrderPrefix = @"(?:nutrient columns|nährstoffspalten)[ \t]*:[ \t]*";
    public const string OrderPattern = @"^[ \t]*" + ColumnOrderPrefix + @"[^\r\n]+$";
    public const string SpokenOrderPattern = @"^[ \t]*(?:nutrient columns in order|nährstoffspalten der reihe nach)(?:[ \t]*[:,][ \t]*|[ \t]+)(?<columns>[^\r\n]+)$";
    public const string PositionNumberAndLink = @"(?<number>[0-9]{1,2}|\p{L}+(?:[- \t]+\p{L}+){0,3})[ \t]+(?:to|auf|zu)[ \t]+";
    public const string PositionPattern = @"^[ \t]*(?:(?:please[ \t]+)?(?:set|correct|change)[ \t]+(?:the[ \t]+)?nutrient column|(?:bitte[ \t]+)?(?:setze|ändere|korrigiere)[ \t]+(?:die[ \t]+)?nährstoffspalte)[ \t]+"
        + PositionNumberAndLink + @"(?<heading>[^|!?\r\n]{1,3600})$";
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
