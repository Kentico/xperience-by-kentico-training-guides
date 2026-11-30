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
/// The handler is created by <see cref="FormSubmissionLegitimateInterestTriggerModule"/>, outside the dependency injection
/// container, so services are resolved with <see cref="CMS.Core.Service.Resolve{TService}()"/> instead of constructor injection.
/// The name is fully qualified because the generated TrainingGuides.Service content type hides CMS.Core.Service.
/// </remarks>
internal sealed class FormSubmissionLegitimateInterestTriggerDispatchHandler
{
    private static readonly TimeSpan throttleWindow = TimeSpan.FromSeconds(10);

    private readonly TriggerDispatchThrottle<(int ContactID, int FormID)> throttle = new(throttleWindow);


    public void Handle(object? sender, CMSEventArgs<IList<IActivityInfo>> e)
    {
        try
        {
            Dispatch(e.Parameter);
        }
        catch (Exception exception)
        {
            // An exception here would break activity logging for the whole site, so it is only logged
            CMS.Core.Service.Resolve<ILogger<FormSubmissionLegitimateInterestTriggerDispatchHandler>>()
                .LogError(exception, "Dispatching the '{Trigger}' automation trigger failed.", FormSubmissionLegitimateInterestTrigger.IDENTIFIER);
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
        var dispatcher = CMS.Core.Service.Resolve<IAutomationTriggerDispatcher>();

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

            // FireTrigger only adds the trigger to a queue that is processed in the background, so waiting for it
            // synchronously inside the event handler does not block activity logging for long
            dispatcher
                .FireTrigger<FormSubmissionLegitimateInterestTrigger>(new AutomationTriggerDispatch(contact, triggerData), CancellationToken.None)
                .GetAwaiter()
                .GetResult();
        }
    }


    // Loads all contacts of the batch in one query instead of one query per activity
    private static Dictionary<int, ContactInfo> GetContacts(IEnumerable<IActivityInfo> activities) =>
        CMS.Core.Service.Resolve<IInfoProvider<ContactInfo>>()
            .Get()
            .WhereIn(nameof(ContactInfo.ContactID), activities.Select(activity => activity.ActivityContactID).Distinct().ToList())
            .ToDictionary(contact => contact.ContactID);
}
