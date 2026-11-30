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
public class ContactFieldCatalog(IProgressiveCache progressiveCache) : IContactFieldCatalog
{
    /// <summary>
    /// Code name of the Contact class
    /// (see https://docs.kentico.com/guides/development/customizations-and-integrations/add-custom-contact-field).
    /// </summary>
    public const string CONTACT_CLASS_NAME = "OM.Contact";

    /// <summary>
    /// Fields the step already sends through its own mapping, or writes itself. Offering them again would only
    /// duplicate them in the CRM record.
    /// </summary>
    private static readonly HashSet<string> excludedFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "ContactFirstName",
        "ContactLastName",
        "ContactEmail",
        "ContactJobTitle",
        "ContactMobilePhone",
        "ContactBusinessPhone",
        "ContactAddress1",
        "ContactCity",
        "ContactZIP",
        "ContactCompanyName",
        CrmSyncResults.CONTACT_STATUS_FIELD_NAME,
        CrmSyncResults.CONTACT_RECORD_ID_FIELD_NAME,
        CrmSyncResults.CONTACT_SYNCED_ON_FIELD_NAME,
    };


    public IReadOnlyList<ContactFieldDescriptor> GetSelectableFields() =>
        // The class definition only changes when a developer edits the Contact class, so a short cache without
        // a dependency is enough (see "CacheSettings" in https://docs.kentico.com/documentation/developers-and-admins/development/caching/data-caching)
        progressiveCache.Load(_ => LoadFields(), new CacheSettings(10, nameof(ContactFieldCatalog), CONTACT_CLASS_NAME));


    private static List<ContactFieldDescriptor> LoadFields() =>
        FormHelper.GetFormInfo(CONTACT_CLASS_NAME, false)
            .GetFields(true, false, includeDummyFields: false)
            .Where(IsSelectable)
            .Select(field => new ContactFieldDescriptor(
                field.Name,
                // Fields added on the Database columns tab often have no caption, so the column name is the fallback
                string.IsNullOrWhiteSpace(field.Caption) ? field.Name : field.Caption))
            .ToList();


    private static bool IsSelectable(FormFieldInfo field) =>
        !excludedFields.Contains(field.Name)
        // Identifiers mean nothing to a salesperson reading the record
        && !field.Name.EndsWith("ID", StringComparison.Ordinal)
        && !field.Name.EndsWith("GUID", StringComparison.Ordinal)
        && field.DataType != FieldDataType.Binary;
}
