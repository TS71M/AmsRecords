using System.Text.RegularExpressions;

namespace AmsRecords.ApplicationPlanner;

public static class AssistantPlanProductRemovalCommand
{
    public const string Named = """^(?:(?:please\s+)?remove|(?:bitte\s+)?entferne)\s+(?:(?:product|(?:das\s+)?produkt)\s+)?"""
        + AssistantPlanProductAdditionCommand.ProductNamePattern
        + """(?:\s+(?:from|aus|von)\s+(?<zone>[^.!?;\r\n]{1,100}))?[.!]?$""";
    public const string ZonePrompt = "Which treatment zone should I remove the product from? Give its exact name.";

    public static bool IsNamedRemoval(string question) => question.Length <= 280
        && !PlannerAlternativeScheduleCommand.ReferencesAttachment(question)
        && Regex.IsMatch(question.Trim(), Named, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public const string Resume = @"^(?:for that product removal|für diese produktentfernung)[,: ]+"
        + @"(?:use (?:the )?(?:zone|area)|verwende (?:die )?(?:zone|fläche))[ \t]+(?<zone>[^?;\r\n]{1,100}?)[.!]?\s*$";
}
