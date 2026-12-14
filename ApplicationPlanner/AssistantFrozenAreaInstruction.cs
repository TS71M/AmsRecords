namespace AmsRecords.ApplicationPlanner;

public static class AssistantFrozenAreaInstruction
{
    public const string Prompt = "Which area unit should I use for that total? Reply with the unit, such as m² or ha.";
    public const string UnitPrefixPattern = @"^\s*(?:area\s+unit|flächeneinheit)\s*:\s*";
    public const string NamePrompt = "What should the frozen area be called? Reply with Area name: followed by the new name.";
    public const string NamePrefixPattern = @"^\s*(?:(?:the\s+)?area\s+name|(?:der\s+)?flächenname)\s*(?::\s*|\s+(?:is|ist)\s+)";

    public const string EnglishManualStart = @"(?:please\s+)?set\s+the\s+manual\s+total\s+for\s+";
    public const string GermanManualStart = @"(?:bitte\s+)?setze\s+die\s+manuelle\s+gesamtfläche\s+für\s+";
    public const string EnglishRecalculateStart = @"(?:please\s+)?recalculate\s+";
    public const string GermanRecalculateStart = @"(?:bitte\s+)?berechne\s+";
    public const string EnglishRenameStart = @"(?:please\s+)?rename\s+";
    public const string GermanRenameStart = @"(?:bitte\s+)?benenne\s+";
    public const string EnglishAreaStart = @"(?:this\s+frozen\s+area\b|(?:the\s+)?frozen\s+area\s+)";
    public const string GermanAreaStart = @"(?:diese\s+eingefrorene\s+fläche\b|(?:die\s+)?eingefrorene\s+fläche\s+)";
    public const string LeadPattern = @"^\s*(?:" + EnglishManualStart + EnglishAreaStart + "|" + GermanManualStart + GermanAreaStart
        + "|" + EnglishRecalculateStart + EnglishAreaStart + "|" + GermanRecalculateStart + GermanAreaStart
        + "|" + EnglishRenameStart + EnglishAreaStart + "|" + GermanRenameStart + GermanAreaStart + ")";
}
