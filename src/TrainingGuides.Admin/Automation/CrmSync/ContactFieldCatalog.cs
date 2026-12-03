using CMS.Core;
using CMS.DataEngine;
using CMS.FormEngine;
using CMS.Helpers;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Reads the fields of the Contact class, so marketers can pick custom contact fields to send to the CRM.
/// </summary>
/// <remarks>
/// Uses <c>FormHelper.GetFormInfo(...).GetFields(...)</c> exactly as the Kentico docs show it
/// (see https://docs.kentico.com/documentation/developers-and-admins/customization/extend-the-administration-interface/ui-form-components/reference-admin-ui-form-components,
/// the <c>IContentTypesFilter</c> example).
/// </remarks>
public class ContactFieldCatalog(IProgressiveCache progressiveCache, ILocalizationService localizationService)
    : IContactFieldCatalog
{
    /// <summary>
    /// Code name of the Contact class
    /// (see https://docs.kentico.com/guides/development/customizations-and-integrations/add-custom-contact-field).
    /// </summary>
    public const string CONTACT_CLASS_NAME = "OM.Contact";

    /// <summary>
    /// Alternative forms of the Contact class that hold field captions, in order of preference.
    /// </summary>
    /// <remarks>
    /// The Contact class definition itself has no captions; the admin UI takes them from its alternative forms.
    /// <i>ContactEdit</i> is the form marketers edit contacts in, so its captions match what they already know.
    /// The other forms fill in captions for fields that <i>ContactEdit</i> hides.
    /// </remarks>
    private static readonly string[] captionSourceForms =
    [
        $"{CONTACT_CLASS_NAME}.ContactEdit",
        $"{CONTACT_CLASS_NAME}.TrainingGuidesFieldsEdit",
        $"{CONTACT_CLASS_NAME}.SetContactFieldValueAutomationStep",
        $"{CONTACT_CLASS_NAME}.PersonalDetailsReadOnly",
    ];

    /// <summary>
    /// Fields the step already sends through its own mapping, or writes itself. Offering them again would only
    /// duplicate them in the CRM record.
    /// </summary>
    private static readonly HashSet<string> excludedFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "ContactEmail",
        "ContactFirstName",
        "ContactLastName",
        "ContactJobTitle",
        "ContactMobilePhone",
        "ContactBusinessPhone",
        "ContactAddress1",
        "ContactCity",
        "ContactZIP",
        "ContactCompanyName",
        "ContactCreated",
        "ContactLastModified",
        "ContactMonitored",
        "ContactBounces",
        "ContactGender",
        "ContactSalesForceLeadReplicationDateTime",
        "ContactSalesForceLeadReplicationDisabled",
        "ContactSalesForceLeadReplicationRequired",
        "ContactSalesForceLeadReplicationSuspensionDateTime",
        "TrainingGuidesContactishIdentifier",
        "TrainingGuidesContactishLastSynced",
        "TrainingGuidesContactishLastUpdated",
        "TrainingGuidesContactishSegmentIdentifiers",
        "TrainingGuidesContactMemberId",
        CrmSyncResults.CONTACT_STATUS_FIELD_NAME,
        CrmSyncResults.CONTACT_RECORD_ID_FIELD_NAME,
        CrmSyncResults.CONTACT_SYNCED_ON_FIELD_NAME,
    };


    public IReadOnlyList<ContactFieldDescriptor> GetSelectableFields() =>
        // The class definition only changes when a developer edits the Contact class, so a short cache without
        // a dependency is enough (see "CacheSettings" in https://docs.kentico.com/documentation/developers-and-admins/development/caching/data-caching)
        progressiveCache.Load(_ => LoadFields(), new CacheSettings(10, nameof(ContactFieldCatalog), CONTACT_CLASS_NAME));


    private List<ContactFieldDescriptor> LoadFields()
    {
        var captions = LoadCaptions();

        return FormHelper.GetFormInfo(CONTACT_CLASS_NAME, false)
            .GetFields(true, true, includeDummyFields: false)
            .Where(IsSelectable)
            // Fields without a caption in any alternative form fall back to the column name
            .Select(field => new ContactFieldDescriptor(
                field.Name,
                captions.TryGetValue(field.Name, out string? caption) ? caption : field.Name))
            .ToList();
    }


    /// <summary>
    /// Maps column names to captions, taking each field's caption from the first alternative form that sets one.
    /// </summary>
    private Dictionary<string, string> LoadCaptions()
    {
        var captions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (string formName in captionSourceForms)
        {
            // GetFormInfo merges the alternative form with the class definition and returns
            // the plain class definition when the alternative form doesn't exist
            var fields = FormHelper.GetFormInfo(formName, false).GetFields(true, true, includeDummyFields: false);

            foreach (var field in fields)
            {
                if (captions.ContainsKey(field.Name))
                {
                    continue;
                }

                // System fields use localization macros such as {$digitalmarketing.contact.firstname$}
                string caption = localizationService.LocalizeString(field.Caption ?? string.Empty);

                if (!string.IsNullOrWhiteSpace(caption))
                {
                    captions[field.Name] = caption;
                }
            }
        }

        return captions;
    }


    private static bool IsSelectable(FormFieldInfo field) =>
        !excludedFields.Contains(field.Name)
        // Identifiers mean nothing to a salesperson reading the record
        && !field.Name.EndsWith("ID", StringComparison.Ordinal)
        && !field.Name.EndsWith("GUID", StringComparison.Ordinal)
        && field.DataType != FieldDataType.Binary;
}
