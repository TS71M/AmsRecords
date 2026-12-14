using System.Text.RegularExpressions;
using Ams.Shared.Assistant;
using AmsRecords.ApplicationPlanner;

namespace AmsRecords.Irrigation;

public static class AssistantCatchCanPointCommand
{
    public const string PointsQuestion = "Give each catch-can point's local X and Y, plus its measured depth or collected volume and container area. Include the units.";
    public const string PositionsQuestion = "What are the missing X and Y positions and their units relative to the irrigation area's local origin?";
    public const string BasisQuestion = "Give either measured depth or both collected volume and container area for each point. Specify the units, including US or Imperial for fluid ounces.";
    public const string ContainerAreaQuestion = "What is the missing container area? Include the point number and an area unit.";

    internal const string CoordinatesLead = @"(?:at\s+|bei\s+)?x(?:\s+|:)";
    internal const string PointNumber = @"(?<index>[0-9]{1,3}|" + AssistantSpokenNumbers.CardinalPhrasePattern + ")";
    public const string DetailLead = @"(?:point|punkt)\s+" + PointNumber + @"\s*:?\s+";
    public const string ContainerArea = @"(?:container\s+area|behälterfläche)";
    public const string DetailLabels = @"(?:(?<x>x)|(?<y>y)|(?<depth>depth|tiefe)|(?<volume>volume|volumen|collected)|(?<area>" + ContainerArea + "))";
    public const string PointListPattern = @"^\s*" + CoordinatesLead;
    public const string PointDetailPattern = @"^\s*" + DetailLead + DetailLabels + @"(?:\s+|:)";
    static readonly Regex PointList = new(PointListPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex PointDetail = new(PointDetailPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool IsTextReply(string answer, bool isPointList)
        => answer.Length is > 0 and <= 4000 && !answer.Contains('?')
            && !PlannerAlternativeScheduleCommand.ReferencesAttachment(answer)
            && (isPointList ? PointList : PointDetail).IsMatch(answer);
}
