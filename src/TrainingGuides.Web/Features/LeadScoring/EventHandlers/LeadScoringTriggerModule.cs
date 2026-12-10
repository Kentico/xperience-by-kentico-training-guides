using CMS;
using CMS.Automation;
using CMS.ContactManagement;
using CMS.Core;
using CMS.DataEngine;
using TrainingGuides.Web.Features.LeadScoring.Automation;
using TrainingGuides.Web.Features.LeadScoring.EventHandlers;
using TrainingGuides.Web.Features.LeadScoring.Shared;

[assembly: RegisterModule(typeof(LeadScoringTriggerModule))]

namespace TrainingGuides.Web.Features.LeadScoring.EventHandlers;

/// <summary>
/// Fires the contact-field automation trigger when a contact is saved.
/// </summary>
/// <remarks>
/// Two handlers, not one, because the two halves of a save know different things.
/// Before the save, the contact still knows which of its columns changed. After the
/// save, it does not, but the new values are safely in the database. The work is
/// split so each half runs where its information exists, and the answer travels
/// between them in the event's own state store.
/// </remarks>
public class LeadScoringTriggerModule : Module
{
    public LeadScoringTriggerModule() : base(nameof(LeadScoringTriggerModule))
    { }

    /// <summary>
    /// How close together two saves of one contact have to be before the second one
    /// is treated as part of the same change and not dispatched.
    /// </summary>
    /// <remarks>
    /// One logical edit often saves a contact more than once — signing in writes the
    /// member's fields and then merges contacts by email, for example. Each save would
    /// otherwise cost a slot in the shared trigger queue.
    /// </remarks>
    public static readonly TimeSpan DISPATCH_WINDOW = TimeSpan.FromSeconds(2);

    /// <summary>
    /// How long a given warning about a misconfigured step is suppressed after it has
    /// been logged once.
    /// </summary>
    public static readonly TimeSpan WARNING_WINDOW = TimeSpan.FromHours(1);

    protected override void OnPreInit(ModulePreInitParameters parameters)
    {
        base.OnPreInit(parameters);

        parameters.Services
            .AddSingleton(new OncePerWindow<int>(DISPATCH_WINDOW, TimeProvider.System));

        parameters.Services
            .AddSingleton(new OncePerWindow<string>(WARNING_WINDOW, TimeProvider.System));

        parameters.Services
            .AddInfoObjectEventHandler<InfoObjectBeforeUpdateEvent<ContactInfo>, ContactBeforeUpdateHandler>();

        parameters.Services
            .AddInfoObjectEventHandler<InfoObjectAfterUpdateEvent<ContactInfo>, ContactAfterUpdateHandler>();
    }
}

/// <summary>
/// Records which contact fields are about to change.
/// </summary>
internal class ContactBeforeUpdateHandler : IInfoObjectEventHandler<InfoObjectBeforeUpdateEvent<ContactInfo>>
{
    public void Handle(InfoObjectBeforeUpdateEvent<ContactInfo> infoObjectEvent) =>
        Record(infoObjectEvent);

    public Task HandleAsync(
        InfoObjectBeforeUpdateEvent<ContactInfo> infoObjectEvent,
        CancellationToken cancellationToken)
    {
        Record(infoObjectEvent);

        return Task.CompletedTask;
    }

    private static void Record(InfoObjectBeforeUpdateEvent<ContactInfo> infoObjectEvent)
    {
        // Columns the lead scoring automation writes itself are dropped here, and that
        // is the whole loop guard. Scoring a contact saves the contact, which would
        // fire this trigger, which would score the contact, for ever. Removing our own
        // columns leaves nothing to report when we were the ones who wrote.
        var changedFields = ContactFieldChangeFilter.RemoveOwnWrites(
            infoObjectEvent.InfoObject.ChangedColumns());

        infoObjectEvent.State.SetValue(
            LeadScoringConstants.CHANGED_FIELDS_STATE_KEY,
            changedFields.ToList());
    }
}

/// <summary>
/// Fires the trigger once the save has gone through.
/// </summary>
internal class ContactAfterUpdateHandler(
    IAutomationTriggerDispatcher automationTriggerDispatcher,
    OncePerWindow<int> dispatchThrottle,
    ILogger<ContactAfterUpdateHandler> logger)
    : IInfoObjectEventHandler<InfoObjectAfterUpdateEvent<ContactInfo>>
{
    // Fire-and-forget is acceptable in an After handler, because the save has already
    // completed and the dispatcher only enqueues work.
    public void Handle(InfoObjectAfterUpdateEvent<ContactInfo> infoObjectEvent) =>
        _ = Fire(infoObjectEvent, CancellationToken.None);

    public Task HandleAsync(
        InfoObjectAfterUpdateEvent<ContactInfo> infoObjectEvent,
        CancellationToken cancellationToken) =>
        Fire(infoObjectEvent, cancellationToken);

    private async Task Fire(
        InfoObjectAfterUpdateEvent<ContactInfo> infoObjectEvent,
        CancellationToken cancellationToken)
    {
        if (!infoObjectEvent.State.TryGetValue(
                LeadScoringConstants.CHANGED_FIELDS_STATE_KEY,
                out List<string>? changedFields)
            || changedFields is null
            || changedFields.Count == 0)
        {
            return;
        }

        if (!dispatchThrottle.TryEnter(infoObjectEvent.InfoObject.ContactID))
        {
            // Another save of this contact went through moments ago. The trigger queue
            // is bounded and shared with the built-in Form trigger, so a burst of saves
            // that all describe one change would cost slots the form rules need.
            logger.LogDebug(
                "Skipped firing the contact field trigger for contact {ContactID}: another save was dispatched within {Window}.",
                infoObjectEvent.InfoObject.ContactID,
                LeadScoringTriggerModule.DISPATCH_WINDOW);

            return;
        }

        try
        {
            await automationTriggerDispatcher.FireTrigger<ContactFieldChangedTrigger>(
                new AutomationTriggerDispatch(
                    infoObjectEvent.InfoObject,
                    new ContactFieldChangedData { ChangedFields = changedFields }),
                cancellationToken);
        }
        catch (Exception exception)
        {
            // A contact must still save even if automation is unhappy. The queue this
            // writes into is bounded and in memory, and drops dispatches when it fills.
            logger.LogError(
                exception,
                "Could not fire the contact field trigger for contact {ContactID}.",
                infoObjectEvent.InfoObject.ContactID);
        }
    }
}
