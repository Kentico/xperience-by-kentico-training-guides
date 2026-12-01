using CMS.Activities;
using CMS.Automation;
using CMS.ContactManagement;
using CMS.DataEngine;
using CMS.DataProtection;
using CMS.FormEngine;
using CMS.OnlineForms;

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
    IInfoProvider<ActivityInfo> activityInfoProvider,
    IInfoProvider<BizFormInfo> bizFormInfoProvider,
    IInfoProvider<ConsentInfo> consentInfoProvider,
    IConsentAgreementService consentAgreementService,
    IContactFieldCatalog contactFieldCatalog,
    IOptions<CrmSyncAutomationOptions> options,
    ILogger<SyncContactToDynamicsAction> logger) : AutomationAction<SyncContactToDynamicsActionProperties>
{
    public const string IDENTIFIER = "TrainingGuides.SyncContactToDynamics";

    /// <summary>Reason stored when the CRM call fails. The details are in the event log.</summary>
    private const string FAILED_REASON = "The CRM call failed. See the event log for details.";

    /// <summary>Window the optional activity summary counts over.</summary>
    private const int ACTIVITY_SUMMARY_DAYS = 30;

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

        bool hasConsent = await HasMarketingConsent(contact, settings.MarketingConsentCodeName);

        if (properties.RequireMarketingConsent && !hasConsent)
        {
            await Record(context, contact, properties,
                CrmSyncOutcome.Skipped($"The contact has not agreed to '{settings.MarketingConsentCodeName}'."),
                cancellationToken);

            return;
        }

        var subject = await Describe(contact, hasConsent, properties, context, cancellationToken);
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
        IReadOnlyList<KeyValuePair<string, string>> matchKeys,
        ContactInfo contact,
        SyncContactToDynamicsActionProperties properties,
        CancellationToken cancellationToken)
    {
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
            AttemptedOn = DateTime.UtcNow,
            Reason = outcome.Reason,
        }, cancellationToken);

        WriteContactFields(contact, outcome);

        await contactInfoProvider.SetAsync(contact);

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
            await activityLogger.Log(contact, properties.RecordType, outcome, cancellationToken);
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
            // values as UTC, which is why CrmSyncResultData.AttemptedOn uses DateTime.UtcNow.
            contact.SetValue(CrmSyncResults.CONTACT_SYNCED_ON_FIELD_NAME, DateTime.Now);
        }
    }

    /// <summary>
    /// Gathers everything the mapping needs, asking only for what the step was configured to send.
    /// </summary>
    private async Task<CrmSyncSubject> Describe(
        ContactInfo contact,
        bool hasConsent,
        SyncContactToDynamicsActionProperties properties,
        AutomationProcessContext context,
        CancellationToken cancellationToken)
    {
        var (form, formItem) = await Submission(context, cancellationToken);

        return new CrmSyncSubject(
            Contact: CrmContactProfile.From(contact),
            FormDisplayName: form?.FormDisplayName,
            SubmittedOn: formItem?.GetDateTimeValue("FormInserted", DateTime.MinValue) is { } inserted
                && inserted != DateTime.MinValue ? inserted : null,
            FormAnswers: properties.IncludeFormAnswers && form is not null && formItem is not null
                ? Answers(form, formItem)
                : [],
            ActivitySummary: properties.IncludeActivitySummary
                ? await ActivitySummary(contact.ContactID, cancellationToken)
                : null,
            HasMarketingConsent: hasConsent)
        {
            ContactFields = ContactFields(contact, properties.IncludedContactFields),
        };
    }

    /// <summary>
    /// The contact fields the marketer picked, labelled with their captions. A field deleted from the Contact class
    /// since the step was saved is skipped with a warning: the rest of the record is still worth sending.
    /// </summary>
    private List<KeyValuePair<string, string>> ContactFields(ContactInfo contact, IEnumerable<string>? fieldNames)
    {
        var fields = new List<KeyValuePair<string, string>>();
        var selected = fieldNames?.ToList() ?? [];

        if (selected.Count == 0)
        {
            return fields;
        }

        var labels = contactFieldCatalog.GetSelectableFields()
            .ToDictionary(field => field.Name, field => field.Label, StringComparer.OrdinalIgnoreCase);

        foreach (string fieldName in selected)
        {
            if (!contact.ContainsColumn(fieldName))
            {
                logger.LogWarning(
                    "Contact field '{FieldName}' is selected in the sync step but does not exist on the Contact class, " +
                    "so it was not sent. Remove it from the step's Contact fields.", fieldName);

                continue;
            }

            if (ContactFieldValue.ToText(contact.GetValue(fieldName)) is { } value)
            {
                fields.Add(new(labels.GetValueOrDefault(fieldName, fieldName), value));
            }
        }

        return fields;
    }

    /// <summary>
    /// The form record that started this process, when one did. A process reached by any other trigger -
    /// or a step placed in a process a marketer later re-pointed - simply has no submission to read, which
    /// is not an error.
    /// </summary>
    private async Task<(BizFormInfo? Form, BizFormItem? Item)> Submission(
        AutomationProcessContext context,
        CancellationToken cancellationToken)
    {
        if (!await context.TriggeredByFormSubmission(cancellationToken))
        {
            return (null, null);
        }

        var triggerData = await context.GetTriggerData<FormSubmissionTriggerData>(cancellationToken);

        if (triggerData is null)
        {
            return (null, null);
        }

        var form = await bizFormInfoProvider.GetAsync(triggerData.BizFormId, cancellationToken);

        if (form is null)
        {
            logger.LogWarning(
                "Form {BizFormID} no longer exists, so the submission could not be read into the CRM payload.",
                triggerData.BizFormId);

            return (null, null);
        }

        string className = DataClassInfoProvider.GetDataClassInfo(form.FormClassID)?.ClassName ?? string.Empty;

        var item = className.Length > 0
            ? BizFormItemProvider.GetItem(triggerData.BizFormItemId, className)
            : null;

        return (form, item);
    }

    /// <summary>
    /// The submitted answers, labelled the way the marketer labelled them in the form builder rather than
    /// by database column, because a salesperson reading the record in Dynamics has never seen this form.
    /// </summary>
    private static List<KeyValuePair<string, string>> Answers(BizFormInfo form, BizFormItem item)
    {
        var definition = DataClassInfoProvider.GetDataClassInfo(form.FormClassID);

        if (definition is null)
        {
            return [];
        }

        var fields = new FormInfo(definition.ClassFormDefinition)
            .GetFields(visible: true, invisible: false, includeSystem: false, onlyPrimaryKeys: false, includeDummyFields: false);

        var answers = new List<KeyValuePair<string, string>>();

        foreach (var field in fields)
        {
            string value = item.GetStringValue(field.Name, string.Empty)?.Trim() ?? string.Empty;

            if (value.Length == 0)
            {
                continue;
            }

            answers.Add(new KeyValuePair<string, string>(field.GetDisplayName(null) ?? field.Name, value));
        }

        return answers;
    }

    /// <summary>
    /// Counts only. Which pages somebody read is their business; that they have been reading is what sales
    /// needs to know before picking up the phone.
    /// </summary>
    private async Task<string> ActivitySummary(int contactId, CancellationToken cancellationToken)
    {
        var activities = await activityInfoProvider.Get()
            .Columns(nameof(ActivityInfo.ActivityType))
            .WhereEquals(nameof(ActivityInfo.ActivityContactID), contactId)
            // Only the two counted types, so a busy contact's other activities are never loaded
            .WhereIn(nameof(ActivityInfo.ActivityType), [PredefinedActivityType.PAGE_VISIT, PredefinedActivityType.BIZFORM_SUBMIT])
            // Server local time, like ActivityCreated itself (see CrmSyncActivityLogger)
            .WhereGreaterOrEquals(nameof(ActivityInfo.ActivityCreated), DateTime.Now.AddDays(-ACTIVITY_SUMMARY_DAYS))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);

        int pageViews = activities.Count(activity => activity.ActivityType == PredefinedActivityType.PAGE_VISIT);
        int submissions = activities.Count(activity => activity.ActivityType == PredefinedActivityType.BIZFORM_SUBMIT);

        return $"{pageViews} page views and {submissions} form submissions in the last {ACTIVITY_SUMMARY_DAYS} days.";
    }

    private async Task<bool> HasMarketingConsent(ContactInfo contact, string consentCodeName)
    {
        var consent = await consentInfoProvider.GetAsync(consentCodeName);

        if (consent is null)
        {
            logger.LogWarning(
                "Consent '{ConsentCodeName}' does not exist, so no contact can be read as having agreed to it. " +
                "Check TrainingGuides:CrmSyncAutomation:MarketingConsentCodeName.", consentCodeName);

            return false;
        }

        return consentAgreementService.IsAgreed(contact, consent);
    }
}
