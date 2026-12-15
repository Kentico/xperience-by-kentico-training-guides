using CMS.Automation;

using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace TrainingGuides.Admin.Automation.CrmSync;

public class CrmSyncResultConditionProperties : IAutomationConditionProperties
{
    public const string RESULT_SYNCED = "synced";

    public const string SOURCE_PROCESS = "process";
    public const string SOURCE_CONTACT = "contact";

    [DropDownComponent(Label = "The sync", Order = 10,
        Options = $"{RESULT_SYNCED};Reached Dynamics, created or updated\n" +
            $"{CrmSyncResults.CREATED};Created a new record\n" +
            $"{CrmSyncResults.UPDATED};Updated a record they already had\n" +
            $"{CrmSyncResults.SKIPPED};Was skipped on purpose\n" +
            $"{CrmSyncResults.FAILED};Failed",
        ExplanationText = "The true branch is taken when the sync matches this. Everything else, including " +
            "a step that never ran, follows the false branch.")]
    public string Result { get; set; } = RESULT_SYNCED;

    [DropDownComponent(Label = "Judge by", Order = 20,
        Options = $"{SOURCE_PROCESS};The last sync step in this process\n" +
            $"{SOURCE_CONTACT};The contact's record right now",
        ExplanationText = "Use this process for a retry branch immediately after a sync step. Use the " +
            "contact's record to ask whether they are in the CRM at all, however they got there.")]
    public string Source { get; set; } = SOURCE_PROCESS;
}
