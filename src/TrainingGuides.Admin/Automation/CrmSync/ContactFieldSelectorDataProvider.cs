using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Offers contact fields in the <i>Include contact fields</i> selector of the sync step.
/// </summary>
/// <remarks>
/// A data provider for the General selector
/// (see https://docs.kentico.com/documentation/developers-and-admins/customization/extend-the-administration-interface/ui-form-components/reference-admin-ui-form-components#general-selector).
/// </remarks>
public class ContactFieldSelectorDataProvider(IContactFieldCatalog catalog) : IGeneralSelectorDataProvider
{
    public Task<PagedSelectListItems<string>> GetItemsAsync(string searchTerm, int pageIndex, CancellationToken cancellationToken)
    {
        var items = catalog.GetSelectableFields()
            .Where(field => string.IsNullOrWhiteSpace(searchTerm)
                || field.Label.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                || field.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
            .OrderBy(field => field.Label, StringComparer.OrdinalIgnoreCase)
            .Select(ToItem)
            .ToList();

        // A class has a few dozen fields at most, so everything fits on one page and pageIndex is ignored
        return Task.FromResult(new PagedSelectListItems<string>
        {
            NextPageAvailable = false,
            Items = items,
        });
    }


    public Task<IEnumerable<ObjectSelectorListItem<string>>> GetSelectedItemsAsync(
        IEnumerable<string> selectedValues,
        CancellationToken cancellationToken)
    {
        var fields = catalog.GetSelectableFields().ToDictionary(field => field.Name, StringComparer.OrdinalIgnoreCase);

        // A field deleted from the Contact class since the step was saved shows as invalid,
        // so the marketer sees that it no longer reaches the CRM
        var items = (selectedValues ?? [])
            .Select(value => fields.TryGetValue(value, out var field)
                ? ToItem(field)
                : new ObjectSelectorListItem<string> { Value = value, Text = value, IsValid = false })
            .ToList();

        return Task.FromResult<IEnumerable<ObjectSelectorListItem<string>>>(items);
    }


    private static ObjectSelectorListItem<string> ToItem(ContactFieldDescriptor field) => new()
    {
        Value = field.Name,
        Text = field.Label,
        IsValid = true,
    };
}
