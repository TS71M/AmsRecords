using System.Text.RegularExpressions;
using Lib.Planning;

namespace AmsRecords.Assistant;

public static class AssistantProductHandlingCommand
{
    const string Lead = @"(?:(?:please|bitte)\s+)?(?:(?:set|change|setze|ändere)\s+)?(?:(?:the|die)\s+)?";
    const string PhysicalField = @"physical\s+form|physische\s+form";
    const string MethodField = @"application\s+method|anwendungsmethode";
    const string Field = "(?:(?<physical>" + PhysicalField + ")|" + MethodField + ")";
    public const string BrowserPattern = @"^\s*" + Lead + "(?:" + PhysicalField + "|" + MethodField + @")\b";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Regex Start = new(@"\A" + Lead + Field + @"\b", Options);
    static readonly Regex Clause = new(@"\A" + Lead + Field + @"(?:(?:\s+(?:to|auf)\s+|\s*:\s*)(?<choice>[^?;\r\n]{1,100}))?\z", Options);
    static readonly Regex Join = new(@"\s*(?:[,;]\s*(?:(?:and|und)\s+)?|\s+(?:and|und)\s+)(?=" + Lead + Field + @"\b)", Options);

    public enum HandlingField { PhysicalForm, ApplicationMethod }

    public readonly record struct Edit(bool Recognized, ProductPhysicalForm? PhysicalForm = null,
        ProductApplicationMethod? ApplicationMethod = null, HandlingField? Missing = null, bool Resumed = false)
    {
        public bool CanResume => Missing.HasValue && (PhysicalForm.HasValue || ApplicationMethod.HasValue);
    }

    public static Edit Read(string question, Func<string, string?> localizedLabel, string? pendingQuestion = null)
    {
        var edit = ReadInstruction(question, localizedLabel);
        if (pendingQuestion is null) return edit;
        var pending = ReadInstruction(pendingQuestion, localizedLabel);
        if (!pending.CanResume) return edit;
        if (!edit.Recognized)
        {
            var choice = question.Trim().TrimEnd('.', '!').TrimEnd();
            return pending.Missing switch
            {
                HandlingField.PhysicalForm when ReadChoice<ProductPhysicalForm>(choice, ProductHandling.Label, localizedLabel) is { } form
                    => new(true, form, pending.ApplicationMethod, Resumed: true),
                HandlingField.ApplicationMethod when ReadChoice<ProductApplicationMethod>(choice, ProductHandling.Label, localizedLabel) is { } method
                    => new(true, pending.PhysicalForm, method, Resumed: true),
                _ => edit
            };
        }
        return pending.Missing switch
        {
            HandlingField.PhysicalForm when edit.ApplicationMethod is null &&
                (edit.PhysicalForm.HasValue || edit.Missing == HandlingField.PhysicalForm)
                => edit with { ApplicationMethod = pending.ApplicationMethod, Resumed = true },
            HandlingField.ApplicationMethod when edit.PhysicalForm is null &&
                (edit.ApplicationMethod.HasValue || edit.Missing == HandlingField.ApplicationMethod)
                => edit with { PhysicalForm = pending.PhysicalForm, Resumed = true },
            _ => edit
        };
    }

    public static string[] ReplyChoices(HandlingField field, Func<string, string?> localizedLabel)
    {
        var labels = field == HandlingField.PhysicalForm
            ? Enum.GetValues<ProductPhysicalForm>().Select(ProductHandling.Label)
            : Enum.GetValues<ProductApplicationMethod>().Select(ProductHandling.Label);
        return labels.SelectMany(label => localizedLabel(label) is { Length: > 0 } translated ? new[] { label, translated } : new[] { label })
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    static Edit ReadInstruction(string question, Func<string, string?> localizedLabel)
    {
        var text = question.Trim().TrimEnd('.', '!').TrimEnd();
        if (text.Length is 0 or > 400 || !Start.IsMatch(text) || text.Contains('?')) return default;

        ProductPhysicalForm? physical = null;
        ProductApplicationMethod? method = null;
        var hasPhysical = false;
        var hasMethod = false;
        foreach (var part in Join.Split(text))
        {
            var clause = Clause.Match(part);
            if (!clause.Success) return new(true);
            var choice = clause.Groups["choice"].Value.Trim().Trim('"', '“', '”', '„').Trim();
            if (clause.Groups["physical"].Success)
            {
                if (hasPhysical) return new(true);
                hasPhysical = true;
                physical = ReadChoice<ProductPhysicalForm>(choice, ProductHandling.Label, localizedLabel);
            }
            else
            {
                if (hasMethod) return new(true);
                hasMethod = true;
                method = ReadChoice<ProductApplicationMethod>(choice, ProductHandling.Label, localizedLabel);
            }
        }
        var missingPhysical = hasPhysical && !physical.HasValue;
        var missingMethod = hasMethod && !method.HasValue;
        if (missingPhysical && missingMethod) return new(true);
        return new(true, physical, method, missingPhysical ? HandlingField.PhysicalForm : missingMethod ? HandlingField.ApplicationMethod : null);
    }

    static T? ReadChoice<T>(string text, Func<T, string> label, Func<string, string?> localizedLabel) where T : struct, Enum
    {
        bool IsMatch(string? value) => string.Equals(text, value, StringComparison.OrdinalIgnoreCase);
        var matches = Enum.GetValues<T>().Where(choice => IsMatch(label(choice)) || IsMatch(localizedLabel(label(choice))))
            .Take(2).ToArray();
        return matches is [var match] ? match : null;
    }
}
