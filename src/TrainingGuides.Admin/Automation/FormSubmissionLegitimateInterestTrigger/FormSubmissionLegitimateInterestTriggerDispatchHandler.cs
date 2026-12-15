using CMS.Activities;
using CMS.Automation;
using CMS.Base;
using CMS.ContactManagement;
using CMS.DataEngine;
using Microsoft.Extensions.Logging;

namespace TrainingGuides.Admin.Automation.FormSubmissionLegitimateInterestTrigger;

/// <summary>
/// Fires <see cref="FormSubmissionLegitimateInterestTrigger"/> for every form submission activity in a batch of logged activities.
/// </summary>
/// <remarks>
/// <see cref="FormSubmissionLegitimateInterestTriggerModule"/> creates one instance when the application starts, with its
/// services taken from the application's service container. One instance, because the throttle has to remember earlier
/// dispatches.
/// </remarks>
internal sealed class FormSubmissionLegitimateInterestTriggerDispatchHandler(
    IAutomationTriggerDispatcher dispatcher,
    IInfoProvider<ContactInfo> contactInfoProvider,
    TimeProvider timeProvider,
    ILogger<FormSubmissionLegitimateInterestTriggerDispatchHandler> logger)
{
    private static readonly TimeSpan throttleWindow = TimeSpan.FromSeconds(10);

    private readonly TriggerDispatchThrottle<(int ContactID, int FormID)> throttle = new(throttleWindow, timeProvider);


    public void Handle(object? sender, CMSEventArgs<IList<IActivityInfo>> e)
    {
        try
        {
            Dispatch(e.Parameter);
        }
        catch (Exception exception)
        {
            // An exception here would break activity logging for the whole site, so it is only logged
            logger.LogError(exception, "Dispatching the '{Trigger}' automation trigger failed.", FormSubmissionLegitimateInterestTrigger.IDENTIFIER);
        }
    }


    private void Dispatch(IList<IActivityInfo>? activities)
    {
        if (activities is null or { Count: 0 })
        {
            return;
        }

        // On a form submission activity, ActivityItemID is the form ID and ActivityItemDetailID the submitted record ID.
        // A batch can hold several submissions of the same form by the same contact, so only the first one is kept.
        var candidates = activities
            .Where(activity => activity.ActivityContactID > 0
                && activity.ActivityItemID > 0
                && PredefinedActivityType.BIZFORM_SUBMIT.Equals(activity.ActivityType, StringComparison.OrdinalIgnoreCase))
            .GroupBy(activity => (activity.ActivityContactID, activity.ActivityItemID))
            .Select(group => group.First())
            .Where(activity => throttle.TryEnter((activity.ActivityContactID, activity.ActivityItemID)))
            .ToList();

        if (candidates.Count == 0)
        {
            return;
        }

        var contacts = GetContacts(candidates);

        foreach (var activity in candidates)
        {
            if (!contacts.TryGetValue(activity.ActivityContactID, out var contact))
            {
                continue;
            }

            var triggerData = new FormSubmissionLegitimateInterestTriggerData
            {
                FormID = activity.ActivityItemID,
                BizFormItemID = activity.ActivityItemDetailID,
                ActivityID = activity.ActivityID,
                Occurred = activity.ActivityCreated
            };

            // The event handler is synchronous, so it waits for the async call - the same pattern the docs use for synchronous
            // event handlers. FireTrigger only enqueues the trigger and returns immediately, so this does not block for long
            // (see https://docs.kentico.com/documentation/developers-and-admins/digital-marketing-setup/automation-customization/automation-custom-triggers#trigger-firing-behavior)
            dispatcher
                .FireTrigger<FormSubmissionLegitimateInterestTrigger>(new AutomationTriggerDispatch(contact, triggerData), CancellationToken.None)
                .GetAwaiter()
                .GetResult();
        }
    }


    // Loads all contacts of the batch in one query instead of one query per activity
    private Dictionary<int, ContactInfo> GetContacts(IEnumerable<IActivityInfo> activities) =>
        contactInfoProvider
            .Get()
            .WhereIn(nameof(ContactInfo.ContactID), activities.Select(activity => activity.ActivityContactID).Distinct().ToList())
            .ToDictionary(contact => contact.ContactID);
}
