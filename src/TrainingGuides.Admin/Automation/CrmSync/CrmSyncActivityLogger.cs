using CMS.Activities;
using CMS.ContactManagement;
using CMS.DataEngine;
using Microsoft.Extensions.Logging;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Writes the <c>crm-sync</c> custom activity that puts a sync on the contact's timeline.
/// </summary>
/// <remarks>
/// Inserts <see cref="ActivityInfo"/> directly rather than going through <c>ICustomActivityLogger</c>,
/// which logs for the <em>current</em> contact of the <em>current</em> request. An automation step runs on
/// a background thread with neither, so the contact and the channel have to be stated rather than inferred.
/// <para>
/// The channel and language are borrowed from the contact's most recent activity, which in a
/// form-triggered process is the submission that started it. An activity has to belong to a channel, and
/// inventing one would put the sync in the wrong place in the reporting.
/// </para>
/// <para>
/// The activity is for the contact's timeline. The docs do not say whether an activity inserted this way starts
/// automation processes, so do not chain processes on it: to start another process after the sync, use the built-in
/// <i>Log custom activity</i> step together with the <i>Custom activity</i> trigger
/// (see https://docs.kentico.com/documentation/developers-and-admins/digital-marketing-setup/set-up-activities/custom-activities).
/// </para>
/// </remarks>
public class CrmSyncActivityLogger(
    IInfoProvider<ActivityInfo> activityInfoProvider,
    TimeProvider timeProvider,
    ILogger<CrmSyncActivityLogger> logger)
{
    /// <summary>
    /// Code name of the custom activity type. Registered in the admin UI under
    /// <c>Contact management - Activity types</c>, and captured in continuous integration.
    /// </summary>
    public const string ACTIVITY_TYPE = "crm-sync";

    public async Task Log(
        ContactInfo contact,
        string recordType,
        CrmSyncOutcome outcome,
        CancellationToken cancellationToken)
    {
        var source = await MostRecentActivity(contact.ContactID, cancellationToken);

        if (source is null)
        {
            logger.LogInformation(
                "Contact {ContactID} has no activities to borrow a channel from, so the CRM sync was not " +
                "added to their timeline. The contact fields still carry the outcome.",
                contact.ContactID);

            return;
        }

        var activity = new ActivityInfo
        {
            ActivityType = ACTIVITY_TYPE,
            ActivityTitle = Title(recordType, outcome),
            ActivityValue = outcome.Result,
            ActivityContactID = contact.ContactID,
            ActivityChannelID = source.ActivityChannelID,
            ActivityLanguageID = source.ActivityLanguageID,
            ActivityCreated = timeProvider.GetLocalNow().DateTime,
        };

        await activityInfoProvider.SetAsync(activity, cancellationToken);
    }

    private static string Title(string recordType, CrmSyncOutcome outcome) => outcome.Result switch
    {
        CrmSyncResults.CREATED or CrmSyncResults.UPDATED =>
            $"Dynamics 365 {recordType} {CrmSyncResults.Describe(outcome.Result)} ({outcome.RecordId})",
        CrmSyncResults.SKIPPED => "Dynamics 365 sync skipped",
        _ => "Dynamics 365 sync failed",
    };

    private async Task<ActivityInfo?> MostRecentActivity(int contactId, CancellationToken cancellationToken)
    {
        var activities = await activityInfoProvider.Get()
            .Columns(nameof(ActivityInfo.ActivityChannelID), nameof(ActivityInfo.ActivityLanguageID))
            .WhereEquals(nameof(ActivityInfo.ActivityContactID), contactId)
            .WhereNotNull(nameof(ActivityInfo.ActivityChannelID))
            .OrderByDescending(nameof(ActivityInfo.ActivityCreated))
            .TopN(1)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);

        return activities.FirstOrDefault();
    }
}
