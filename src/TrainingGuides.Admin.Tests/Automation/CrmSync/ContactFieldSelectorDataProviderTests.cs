using TrainingGuides.Admin.Automation.CrmSync;

namespace TrainingGuides.Admin.Tests.Automation.CrmSync;

public class ContactFieldSelectorDataProviderTests
{
    private readonly ContactFieldSelectorDataProvider provider = new(new FakeCatalog(
        new ContactFieldDescriptor("TrainingGuidesContactInterest", "Interest"),
        new ContactFieldDescriptor("TrainingGuidesContactFavoriteCoffee", "Favorite coffee")));


    [Fact]
    public async Task GetItemsAsync_NoSearchTerm_ReturnsAllFieldsByLabel()
    {
        var page = await provider.GetItemsAsync(string.Empty, 0, CancellationToken.None);

        Assert.Equal(["Favorite coffee", "Interest"], page.Items.Select(item => item.Text));
        Assert.False(page.NextPageAvailable);
    }


    [Fact]
    public async Task GetItemsAsync_SearchTerm_MatchesLabelIgnoringCase()
    {
        var page = await provider.GetItemsAsync("coff", 0, CancellationToken.None);

        var item = Assert.Single(page.Items);
        Assert.Equal("TrainingGuidesContactFavoriteCoffee", item.Value);
    }


    [Fact]
    public async Task GetSelectedItemsAsync_DeletedField_IsMarkedInvalid()
    {
        var items = (await provider.GetSelectedItemsAsync(
            ["TrainingGuidesContactInterest", "TrainingGuidesContactRemoved"], CancellationToken.None)).ToList();

        Assert.True(items[0].IsValid);
        Assert.Equal("Interest", items[0].Text);
        Assert.False(items[1].IsValid);
        Assert.Equal("TrainingGuidesContactRemoved", items[1].Value);
    }


    private sealed class FakeCatalog(params ContactFieldDescriptor[] fields) : IContactFieldCatalog
    {
        public IReadOnlyList<ContactFieldDescriptor> GetSelectableFields() => fields;
    }
}
