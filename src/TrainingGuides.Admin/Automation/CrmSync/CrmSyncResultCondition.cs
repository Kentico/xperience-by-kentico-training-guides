using CMS.Automation;
using CMS.ContactManagement;
using Kentico.Xperience.Admin.Base;
using Microsoft.Extensions.Logging;
using TrainingGuides.Admin.Automation.CrmSync;

[assembly: RegisterAutomationCondition<CrmSyncResultCondition>(
    identifier: CrmSyncResultCondition.IDENTIFIER,
    displayName: "CRM sync result is",
    Description = "Branches on how the last Sync to Dynamics 365 step went - synced, skipped or failed - " +
        "so a process can retry, notify, or simply carry on.",
    IconName = Icons.CheckCircle)]

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Reads the outcome the sync step recorded, either from this process or from the contact, and branches
/// on it.
/// </summary>
/// <remarks>
/// Reading from the process is what makes a retry branch correct: it holds the result of a sync step that ran
/// in this process, or nothing if none has. The contact field holds the result of the last sync anywhere -
/// any process, possibly months ago - so a condition placed before the first sync step of a process would
/// read a stale result from it.
/// <para>
/// Read-only by design, as conditions should be - it evaluates what the preceding action produced and
/// touches nothing. The false branch is the safe default: a condition that times out or throws follows it,
/// and on this condition that means "not synced", which is the branch that retries.
/// </para>
/// </remarks>
public class CrmSyncResultCondition(ILogger<CrmSyncResultCondition> logger)
    : AutomationCondition<CrmSyncResultConditionProperties>
{
    public const string IDENTIFIER = "TrainingGuides.CrmSyncResultCondition";

    public override async Task<bool> Evaluate(
        CrmSyncResultConditionProperties properties,
        AutomationProcessContext context,
        CancellationToken cancellationToken)
    {
        string? result = await ResolveResult(properties, context, cancellationToken);

        return properties.Result switch
        {
            CrmSyncResultConditionProperties.RESULT_SYNCED => CrmSyncResults.IsSuccess(result),
            string expected => result == expected,
            _ => throw new NotImplementedException(),
        };
    }

    private async Task<string?> ResolveResult(
        CrmSyncResultConditionProperties properties,
        AutomationProcessContext context,
        CancellationToken cancellationToken)
    {
        if (properties.Source == CrmSyncResultConditionProperties.SOURCE_CONTACT)
        {
            var contact = await context.GetProcessedObject(cancellationToken);

            if (!contact.ContainsColumn(CrmSyncResults.CONTACT_STATUS_FIELD_NAME))
            {
                logger.LogWarning(
                    "Contact field '{FieldName}' does not exist, so every contact reads as never synced.",
                    CrmSyncResults.CONTACT_STATUS_FIELD_NAME);

                return null;
            }

            return CrmSyncResults.Normalize(
                contact.GetValue(CrmSyncResults.CONTACT_STATUS_FIELD_NAME, null as string));
        }

        var syncResult = await context.GetProcessData<CrmSyncResultData>(cancellationToken);

        if (syncResult is not null)
        {
            return CrmSyncResults.Normalize(syncResult.Result);
        }

        // No sync step has run in this process - it was placed after this condition, or on a branch that
        // bypasses it. Saying so is more useful than silently reading the contact, because the fix is to
        // move a step rather than to change this condition.
        logger.LogWarning(
            "No CRM sync has run in this process, so the condition followed the false branch. Put a " +
            "'Sync to Dynamics 365' step before it, or switch 'Judge by' to the contact's record.");

        return null;
    }
}
