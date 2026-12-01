using TrainingGuides.Admin.Automation.CrmSync;

namespace TrainingGuides.Admin.Tests.Automation.CrmSync;

public class ContactFieldSelectorDataProviderTests
{
    [Fact]
    public async Task GetSelectedItemsAsync_DeletedField_IsMarkedInvalid()
    {
        var provider = new ContactFieldSelectorDataProvider(
            new FakeCatalog(new ContactFieldDescriptor("TrainingGuidesContactInterest", "Interest")));

        var items = (await provider.GetSelectedItemsAsync(
            ["TrainingGuidesContactInterest", "TrainingGuidesContactRemoved"], CancellationToken.None)).ToList();

        Assert.True(items[0].IsValid);
        Assert.Equal("Interest", items[0].Text);
        Assert.False(items[1].IsValid);
    }


    private sealed class FakeCatalog(params ContactFieldDescriptor[] fields) : IContactFieldCatalog
    {
        public IReadOnlyList<ContactFieldDescriptor> GetSelectableFields() => fields;
    }
}
