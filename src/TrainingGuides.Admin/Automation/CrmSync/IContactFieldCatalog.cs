namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// A contact field a marketer can choose to send to the CRM.
/// </summary>
/// <param name="Name">Column name on the Contact class, used to read the value.</param>
/// <param name="Label">Text shown to the marketer and written into the CRM record.</param>
public record ContactFieldDescriptor(string Name, string Label);


/// <summary>
/// Lists the contact fields the sync step can send.
/// </summary>
/// <remarks>
/// An interface so that the selector and the action can be tested without reading the Contact class definition from
/// the database. <see cref="ContactFieldCatalog"/> is the real implementation.
/// </remarks>
public interface IContactFieldCatalog
{
    IReadOnlyList<ContactFieldDescriptor> GetSelectableFields();
}
