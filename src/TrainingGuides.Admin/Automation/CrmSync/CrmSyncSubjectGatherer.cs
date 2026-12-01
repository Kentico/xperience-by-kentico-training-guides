using CMS.Activities;
using CMS.Automation;
using CMS.ContactManagement;
using CMS.DataEngine;
using CMS.DataProtection;
using CMS.FormEngine;
using CMS.OnlineForms;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Collects everything the sync step needs to know about a contact: whether they agreed to be passed to sales,
/// the form submission that started the process, and the optional extras the step was configured to send.
/// </summary>
/// <remarks>
/// The <i>Gather</i> phase of <see cref="SyncContactToDynamicsAction"/>, kept out of the action so the action only
/// decides the order of things (guard, gather, build, send, record) and this class does the reading. Nothing here
/// writes data.
/// </remarks>
public class CrmSyncSubjectGatherer(
    IInfoProvider<ActivityInfo> activityInfoProvider,
    IInfoProvider<BizFormInfo> bizFormInfoProvider,
    IInfoProvider<DataClassInfo> dataClassInfoProvider,
    IInfoProvider<ConsentInfo> consentInfoProvider,
    IConsentAgreementService consentAgreementService,
    IContactFieldCatalog contactFieldCatalog,
    IOptions<CrmSyncAutomationOptions> options,
    TimeProvider timeProvider,
    ILogger<CrmSyncSubjectGatherer> logger)
{
    /// <summary>System column every form record has, holding when it was submitted.</summary>
    private const string FORM_INSERTED_COLUMN = "FormInserted";

    /// <summary>Window the optional activity summary counts over.</summary>
    private const int ACTIVITY_SUMMARY_DAYS = 30;


    /// <summary>
    /// Whether the contact agreed to the consent configured in <see cref="CrmSyncAutomationOptions.MarketingConsentCodeName"/>.
    /// A consent that does not exist counts as not agreed.
    /// </summary>
    public async Task<bool> HasMarketingConsent(ContactInfo contact, CancellationToken cancellationToken)
    {
        string consentCodeName = options.Value.MarketingConsentCodeName;
        var consent = await consentInfoProvider.GetAsync(consentCodeName, cancellationToken);

        if (consent is null)
        {
            logger.LogWarning(
                "Consent '{ConsentCodeName}' does not exist, so no contact can be read as having agreed to it. " +
                "Check TrainingGuides:CrmSyncAutomation:MarketingConsentCodeName.", consentCodeName);

            return false;
        }

        // Synchronous: the consent API documents no asynchronous variant (see https://docs.kentico.com/api/configuration/consents)
        return consentAgreementService.IsAgreed(contact, consent);
    }


    /// <summary>
    /// Gathers everything the mapping needs, asking only for what the step was configured to send.
    /// </summary>
    public async Task<CrmSyncSubject> Gather(
        ContactInfo contact,
        bool hasConsent,
        SyncContactToDynamicsActionProperties properties,
        AutomationProcessContext context,
        CancellationToken cancellationToken)
    {
        var (form, formClass, formItem) = await Submission(context, cancellationToken);

        return new CrmSyncSubject(
            Contact: CrmContactProfile.From(contact),
            FormDisplayName: form?.FormDisplayName,
            SubmittedOn: formItem?.GetDateTimeValue(FORM_INSERTED_COLUMN, DateTime.MinValue) is { } inserted
                && inserted != DateTime.MinValue ? inserted : null,
            FormAnswers: properties.IncludeFormAnswers && formClass is not null && formItem is not null
                ? Answers(formClass, formItem)
                : [],
            ActivitySummary: properties.IncludeActivitySummary
                ? await ActivitySummary(contact.ContactID, cancellationToken)
                : null,
            HasMarketingConsent: hasConsent)
        {
            ContactFields = ContactFields(contact, properties.IncludedContactFields),
            PreparedOn = timeProvider.GetLocalNow().DateTime,
        };
    }


    /// <summary>
    /// The form record that started this process, when one did. A process reached by any other trigger -
    /// or a step placed in a process a marketer later re-pointed - simply has no submission to read, which
    /// is not an error.
    /// </summary>
    private async Task<(BizFormInfo? Form, DataClassInfo? FormClass, BizFormItem? Item)> Submission(
        AutomationProcessContext context,
        CancellationToken cancellationToken)
    {
        if (!await context.TriggeredByFormSubmission(cancellationToken))
        {
            return (null, null, null);
        }

        var triggerData = await context.GetTriggerData<FormSubmissionTriggerData>(cancellationToken);

        if (triggerData is null)
        {
            return (null, null, null);
        }

        var form = await bizFormInfoProvider.GetAsync(triggerData.BizFormId, cancellationToken);

        if (form is null)
        {
            logger.LogWarning(
                "Form {BizFormID} no longer exists, so the submission could not be read into the CRM payload.",
                triggerData.BizFormId);

            return (null, null, null);
        }

        // Query through the injected provider rather than the static DataClassInfoProvider, so the lookup goes through
        // dependency injection and runs asynchronously. IInfoProvider<DataClassInfo> has no GetAsync(id) overload.
        var formClass = (await dataClassInfoProvider.Get()
            .WhereEquals(nameof(DataClassInfo.ClassID), form.FormClassID)
            .TopN(1)
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken))
            .FirstOrDefault();

        // BizFormItemProvider is the documented API for reading form records, and the docs show no asynchronous or
        // injectable alternative, so this one call stays static and synchronous
        // (see https://docs.kentico.com/documentation/developers-and-admins/development/content-retrieval#retrieve-form-data)
        var item = formClass is not null
            ? BizFormItemProvider.GetItem(triggerData.BizFormItemId, formClass.ClassName)
            : null;

        return (form, formClass, item);
    }


    /// <summary>
    /// The submitted answers, labelled the way the marketer labelled them in the form builder rather than
    /// by database column, because a salesperson reading the record in Dynamics has never seen this form.
    /// </summary>
    private static List<LabelledValue> Answers(DataClassInfo formClass, BizFormItem item)
    {
        var fields = new FormInfo(formClass.ClassFormDefinition)
            .GetFields(visible: true, invisible: false, includeSystem: false, onlyPrimaryKeys: false, includeDummyFields: false);

        var answers = new List<LabelledValue>();

        foreach (var field in fields)
        {
            string value = item.GetStringValue(field.Name, string.Empty)?.Trim() ?? string.Empty;

            if (value.Length == 0)
            {
                continue;
            }

            answers.Add(new LabelledValue(field.GetDisplayName(null) ?? field.Name, value));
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
            .WhereGreaterOrEquals(nameof(ActivityInfo.ActivityCreated), timeProvider.GetLocalNow().DateTime.AddDays(-ACTIVITY_SUMMARY_DAYS))
            .GetEnumerableTypedResultAsync(cancellationToken: cancellationToken);

        int pageViews = activities.Count(activity => activity.ActivityType == PredefinedActivityType.PAGE_VISIT);
        int submissions = activities.Count(activity => activity.ActivityType == PredefinedActivityType.BIZFORM_SUBMIT);

        return $"{pageViews} page views and {submissions} form submissions in the last {ACTIVITY_SUMMARY_DAYS} days.";
    }


    /// <summary>
    /// The contact fields the marketer picked, labelled with their captions. A field deleted from the Contact class
    /// since the step was saved is skipped with a warning: the rest of the record is still worth sending.
    /// </summary>
    private List<LabelledValue> ContactFields(ContactInfo contact, IEnumerable<string>? fieldNames)
    {
        var fields = new List<LabelledValue>();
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
}
