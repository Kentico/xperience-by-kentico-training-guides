using CMS.Automation;
using CMS.ContactManagement;
using CMS.DataEngine;

using Kentico.Xperience.Admin.Base;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TrainingGuides.Admin.Automation.CrmSync;

[assembly: RegisterAutomationAction<SyncContactToDynamicsAction>(
    identifier: SyncContactToDynamicsAction.IDENTIFIER,
    displayName: "Sync to Dynamics 365",
    Description = "Opens or updates a lead or a contact in Microsoft Dynamics 365 for the person in this " +
        "process, with the topic, source, rating, owner and note the step is configured with.",
    IconName = Icons.ArrowsCrooked)]

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Sends the contact to Dynamics 365 and records what happened, on the contact and in the process.
/// </summary>
/// <remarks>
/// The sync itself is simulated - this is a sample project and no request leaves the application - but
/// everything around it is real: the consent gate, the field mapping, the duplicate policy, the outcome
/// written to the contact and the activity on their timeline. Swapping <see cref="ICrmClient"/> for an
/// implementation that talks to Dataverse would change nothing else.
/// <para>
/// The step writes the outcome itself rather than leaving it to a following <c>Set contact field value</c>
/// step, for two reasons: only the step knows the record identifier the CRM handed back, and a process
/// author who forgets to wire the write on the failure branch loses exactly the outcome worth keeping.
/// </para>
/// </remarks>
public class SyncContactToDynamicsAction(
    ICrmClient crmClient,
    CrmSyncActivityLogger activityLogger,
    IInfoProvider<ContactInfo> contactInfoProvider,
    CrmSyncSubjectGatherer gatherer,
    IOptions<CrmSyncAutomationOptions> options,
    TimeProvider timeProvider,
    ILogger<SyncContactToDynamicsAction> logger) : AutomationAction<SyncContactToDynamicsActionProperties>
{
    public const string IDENTIFIER = "TrainingGuides.SyncContactToDynamics";

    /// <summary>Reason stored when the CRM call fails. The details are in the event log.</summary>
    private const string FAILED_REASON = "The CRM call failed. See the event log for details.";

    public override async Task Execute(
        SyncContactToDynamicsActionProperties properties,
        AutomationProcessContext context,
        CancellationToken cancellationToken)
    {
        var contact = await context.GetProcessedObject(cancellationToken);
        var settings = options.Value;

        if (!settings.Enabled)
        {
            await Record(context, contact, properties,
                CrmSyncOutcome.Skipped("CRM sync is turned off for this environment."), cancellationToken);

            return;
        }

        string email = contact.ContactEmail?.Trim() ?? string.Empty;

        if (email.Length == 0)
        {
            // Every duplicate detection rule in this integration keys on the e-mail address, so a contact
            // without one cannot be matched and would create a new record on every single submission.
            await Record(context, contact, properties,
                CrmSyncOutcome.Skipped("The contact has no e-mail address to identify them by."), cancellationToken);

            return;
        }

        bool hasConsent = await gatherer.HasMarketingConsent(contact, cancellationToken);

        if (properties.RequireMarketingConsent && !hasConsent)
        {
            await Record(context, contact, properties,
                CrmSyncOutcome.Skipped($"The contact has not agreed to '{settings.MarketingConsentCodeName}'."),
                cancellationToken);

            return;
        }

        var subject = await gatherer.Gather(contact, hasConsent, properties, context, cancellationToken);
        var record = DynamicsRecordBuilder.Build(subject, properties);

        logger.LogInformation(
            "Dynamics 365 payload prepared for contact {ContactID}, personal values redacted: {Payload}",
            contact.ContactID,
            DynamicsPayloadRedactor.Redact(record));

        var matchKeys = DynamicsRecordBuilder.MatchKeys(subject.Contact, properties);
        var outcome = await Send(record, matchKeys, contact, properties, cancellationToken);

        await Record(context, contact, properties, outcome, cancellationToken);
    }

    private async Task<CrmSyncOutcome> Send(
        DynamicsRecord record,
        IReadOnlyList<CrmMatchKey> matchKeys,
        ContactInfo contact,
        SyncContactToDynamicsActionProperties properties,
        CancellationToken cancellationToken)
    {
        // With DUPLICATE_CREATE, a retry after a CrmClientException can create a second record if the first call
        // reached the CRM before failing (for example a timeout on the response). The option's help text warns about it.
        var request = new CrmSyncRequest(record, matchKeys, properties.DuplicateHandling);

        try
        {
            return await crmClient.Upsert(request, cancellationToken);
        }
        catch (CrmClientException exception)
        {
            // An expected outcome rather than a broken step: the CRM is a system this application does not
            // control. The process branches on it, so it has to come back as a result and not as a throw.
            // Any other exception is a bug and is left to propagate (see CrmClientException).
            logger.LogError(exception,
                "Sync to Dynamics 365 failed for contact {ContactID}.", contact.ContactID);

            // Process data is kept as long as the process instance and must not hold personal data. An exception
            // message can contain anything (URLs, request content), so it goes to the event log only.
            return CrmSyncOutcome.Failed(FAILED_REASON);
        }
    }

    /// <summary>
    /// Writes the outcome everywhere it is read from: the contact, this process, the timeline and the log.
    /// </summary>
    private async Task Record(
        AutomationProcessContext context,
        ContactInfo contact,
        SyncContactToDynamicsActionProperties properties,
        CrmSyncOutcome outcome,
        CancellationToken cancellationToken)
    {
        await context.SetProcessData(new CrmSyncResultData
        {
            Result = outcome.Result,
            RecordId = outcome.RecordId,
            RecordType = properties.RecordType,
            AttemptedOn = timeProvider.GetUtcNow().UtcDateTime,
            Reason = outcome.Reason,
        }, cancellationToken);

        // Loaded again rather than saving the copy read at the start of the step: the CRM call in between can take
        // seconds, and the docs do not say whether saving writes only the changed columns. A fresh copy narrows the
        // window in which a change another process made to the contact could be overwritten; it does not close it.
        var current = await contactInfoProvider.GetAsync(contact.ContactID, cancellationToken);

        if (current is null)
        {
            // Deleted while the step ran (for example by a data erasure request). Saving the old copy would bring
            // personal data back, so only the process data and the log keep the outcome.
            logger.LogWarning(
                "Contact {ContactID} no longer exists, so the CRM sync outcome was not stored on the contact.",
                contact.ContactID);

            return;
        }

        WriteContactFields(current, outcome);

        if (current.HasChanged)
        {
            await contactInfoProvider.SetAsync(current, cancellationToken);
        }

        if (CrmSyncResults.IsSuccess(outcome.Result))
        {
            logger.LogInformation(
                "Contact {ContactID} {Result} in Dynamics 365 as {RecordType} {RecordID}.",
                contact.ContactID, CrmSyncResults.Describe(outcome.Result), properties.RecordType, outcome.RecordId);
        }
        else
        {
            logger.LogWarning(
                "Contact {ContactID} was not synced to Dynamics 365 ({Result}): {Reason}",
                contact.ContactID, CrmSyncResults.Describe(outcome.Result), outcome.Reason);
        }

        if (properties.LogActivity)
        {
            await activityLogger.Log(current, properties.RecordType, outcome, cancellationToken);
        }
    }

    private void WriteContactFields(ContactInfo contact, CrmSyncOutcome outcome)
    {
        // The fields are custom columns on a system class, so a project restored without the Contact class
        // changes has nowhere to put the outcome. A warning beats a failed step: the record still reached
        // the CRM, and the process can still branch on the process data.
        if (!contact.ContainsColumn(CrmSyncResults.CONTACT_STATUS_FIELD_NAME))
        {
            logger.LogWarning(
                "Contact field '{FieldName}' does not exist, so the sync outcome was not stored on the " +
                "contact. Add it as a nullable {Length} character text field on the Contact class.",
                CrmSyncResults.CONTACT_STATUS_FIELD_NAME, CrmSyncResults.MAX_STATUS_LENGTH);

            return;
        }

        contact.SetValue(CrmSyncResults.CONTACT_STATUS_FIELD_NAME, outcome.Result);

        // A skipped or failed attempt leaves the previous record id and timestamp in place. They are still
        // true - the record is still in the CRM - and clearing them would lose the only pointer to it.
        if (!CrmSyncResults.IsSuccess(outcome.Result))
        {
            return;
        }

        if (contact.ContainsColumn(CrmSyncResults.CONTACT_RECORD_ID_FIELD_NAME))
        {
            contact.SetValue(CrmSyncResults.CONTACT_RECORD_ID_FIELD_NAME, outcome.RecordId);
        }

        if (contact.ContainsColumn(CrmSyncResults.CONTACT_SYNCED_ON_FIELD_NAME))
        {
            // Server local time, like the system's own contact columns (ContactCreated, ContactLastModified), so the
            // admin UI shows it next to them consistently. Process data is different: Xperience stores its DateTime
            // values as UTC, which is why CrmSyncResultData.AttemptedOn uses the UTC time.
            contact.SetValue(CrmSyncResults.CONTACT_SYNCED_ON_FIELD_NAME, timeProvider.GetLocalNow().DateTime);
        }
    }
}
