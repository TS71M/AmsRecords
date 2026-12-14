using AmsRecords.Ibus;
using static AmsRecords.Ibus.IbuEffectiveModuleAccessDtos;

namespace AmsRecords.Assistant;

public static class AssistantModuleAccessDenial
{
    public const string FieldUnavailable = "I couldn’t access the requested field with your account.";
    public const string AccessUnverified = "I couldn’t verify your current access to {0}.";

    public static string? Reason(IbuEffectiveModuleAccessDto access, bool edit, bool fieldScoped) => access switch
    {
        { IsReleased: false } => "{0} is unavailable to your organization.",
        { IsOrganizationEnabled: false } => "{0} is disabled for your organization.",
        { IsFieldEnabled: false } when fieldScoped => "{0} is disabled for this field.",
        { IsOutsideModuleFieldScope: true } when fieldScoped => "This field is outside your organization’s scope for {0}.",
        { CanEdit: false } when edit => fieldScoped
            ? "You need {0} edit permission for this field."
            : "You need {0} edit permission in this workspace.",
        { CanView: false } when !edit => fieldScoped
            ? "You need {0} view permission for this field."
            : "You need {0} view permission in this workspace.",
        _ => null
    };

    public static string Title(string moduleKey) => ModuleMenuCatalog.Find(moduleKey)?.Title ?? moduleKey;
}
