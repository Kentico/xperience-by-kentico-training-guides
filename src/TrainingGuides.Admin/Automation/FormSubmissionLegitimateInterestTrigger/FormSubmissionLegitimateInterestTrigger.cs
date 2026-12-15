using CMS.Automation;
using CMS.DataEngine;
using CMS.Helpers;
using CMS.OnlineForms;
using Kentico.Xperience.Admin.Base;
using Microsoft.Extensions.Logging;
using TrainingGuides.Admin.Automation.FormSubmissionLegitimateInterestTrigger;

[assembly: RegisterAutomationTrigger<FormSubmissionLegitimateInterestTrigger>(
    identifier: FormSubmissionLegitimateInterestTrigger.IDENTIFIER,
    displayName: "Forms submission (Legitimate interest)",
    Description = "Starts a process for any contact who submits the selected forms, including visitors without tracking consent. "
        + "Intended only for legitimate-interest actions, in scenarios where the built-in Form submission "
        + "trigger does not suffice, for example when starting the process depends on more complex evaluation.",
    IconName = Icons.Form)]

namespace TrainingGuides.Admin.Automation.FormSubmissionLegitimateInterestTrigger;

/// <summary>
/// Starts an automation process when a contact submits one of the forms selected in the process,
/// including visitors who have not given tracking consent.
/// </summary>
/// <remarks>
/// <para>
/// The built-in Form submission trigger already supports legitimate interest. A custom trigger has to obtain the contact
/// itself, and a visitor who has not agreed to tracking may have no current contact to take it from. Xperience still logs
/// form submission activities for such visitors, based on legitimate interest
/// (see https://docs.kentico.com/documentation/developers-and-admins/digital-marketing-setup/set-up-activities#activity-logging-based-on-legitimate-interest),
/// so this trigger reads the contact ID from those activities and loads the contact from it. Use it only for
/// legitimate-interest actions, never for unsolicited marketing.
/// </para>
/// <para>
/// Use it as a starting point when the built-in trigger does not suffice: extend <see cref="Evaluate"/> with your own
/// conditions for when a submission starts a process.
/// </para>
/// <para>
/// Flow: <see cref="FormSubmissionLegitimateInterestTriggerModule"/> listens to logged activities →
/// <see cref="FormSubmissionLegitimateInterestTriggerDispatchHandler"/> filters and throttles them and fires the trigger →
/// <see cref="Evaluate"/> decides whether a given process starts.
/// </para>
/// </remarks>
public class FormSubmissionLegitimateInterestTrigger(
    IInfoProvider<BizFormInfo> bizFormInfoProvider,
    IProgressiveCache progressiveCache,
    ILogger<FormSubmissionLegitimateInterestTrigger> logger)
    : AutomationTrigger<FormSubmissionLegitimateInterestTriggerData, FormSubmissionLegitimateInterestTriggerProperties>
{
    /// <summary>
    /// Unique identifier of the trigger. It is stored with every process that uses the trigger, so it must never change.
    /// </summary>
    public const string IDENTIFIER = "TrainingGuides.FormSubmissionLegitimateInterestTrigger";


    /// <summary>
    /// Returns <c>true</c> when the submitted form is one of the forms selected in the process.
    /// </summary>
    public override async Task<bool> Evaluate(
        AutomationTriggerContext context,
        FormSubmissionLegitimateInterestTriggerProperties properties,
        FormSubmissionLegitimateInterestTriggerData triggerData,
        CancellationToken cancellationToken)
    {
        var selectedForms = properties.Forms?
            .Select(form => form.ObjectCodeName)
            .Where(codeName => !string.IsNullOrWhiteSpace(codeName))
            .ToList() ?? [];

        if (selectedForms.Count == 0)
        {
            logger.LogWarning("Automation trigger '{Trigger}' is not configured with any form and can never start a process.", IDENTIFIER);

            return false;
        }

        var formNamesById = await GetFormNamesById(cancellationToken);

        return formNamesById.TryGetValue(triggerData.FormID, out string? submittedForm)
            && selectedForms.Contains(submittedForm, StringComparer.OrdinalIgnoreCase);
    }


    /// <summary>
    /// Returns code names of all forms indexed by their ID.
    /// </summary>
    /// <remarks>
    /// Evaluate runs once for every fired trigger and every process that uses it, so the map is cached instead of being
    /// queried each time. The cache is cleared whenever any form changes.
    /// </remarks>
    private Task<Dictionary<int, string>> GetFormNamesById(CancellationToken cancellationToken) =>
        progressiveCache.LoadAsync(async (cacheSettings, token) =>
        {
            var forms = await bizFormInfoProvider
                .Get()
                .Columns(nameof(BizFormInfo.FormID), nameof(BizFormInfo.FormName))
                .GetEnumerableTypedResultAsync(cancellationToken: token);

            if (cacheSettings.Cached)
            {
                cacheSettings.CacheDependency = CacheHelper.GetCacheDependency($"{BizFormInfo.OBJECT_TYPE}|all");
            }

            return forms.ToDictionary(form => form.FormID, form => form.FormName);
        }, new CacheSettings(60, nameof(FormSubmissionLegitimateInterestTrigger), nameof(GetFormNamesById)), cancellationToken);
}
