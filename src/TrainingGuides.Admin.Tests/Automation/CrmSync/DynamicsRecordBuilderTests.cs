using System.Reflection;

using Kentico.Xperience.Admin.Base.FormAnnotations;

using Microsoft.Extensions.DependencyInjection;

using TrainingGuides.Admin.Automation.CrmSync;

namespace TrainingGuides.Admin.Tests.Automation.CrmSync;

public class DynamicsRecordBuilderTests
{
    [Fact]
    public void Build_LeadWithProfile_MapsNameAndEmail()
    {
        var contact = new CrmContactProfile("JANE", "doe", "Jane.Doe@Example.com");

        var record = DynamicsRecordBuilder.Build(Subject(contact), new SyncContactToDynamicsActionProperties());

        Assert.Equal("leads", record.EntitySetName);
        Assert.Equal("Jane", record.Attributes["firstname"]);
        Assert.Equal("Doe", record.Attributes["lastname"]);
        Assert.Equal("jane.doe@example.com", record.Attributes["emailaddress1"]);
        Assert.Equal(8, record.Attributes[DynamicsSchema.LEAD_SOURCE_CODE]);
        Assert.Equal(2, record.Attributes[DynamicsSchema.LEAD_QUALITY_CODE]);
    }


    [Fact]
    public void Build_WithContactFields_WritesOneLabelledLinePerField()
    {
        var subject = Subject(new CrmContactProfile("Jane", "Doe", "jane@example.com")) with
        {
            ContactFields = [new("Interest", "Nature spotlight"), new("Favorite coffee", "Flat white")],
        };

        var record = DynamicsRecordBuilder.Build(subject, new SyncContactToDynamicsActionProperties());

        Assert.Equal("Interest: Nature spotlight\nFavorite coffee: Flat white",
            ((string)record.Attributes["tg_contactdetails"]!).ReplaceLineEndings("\n"));
    }


    [Theory]
    [InlineData(nameof(SyncContactToDynamicsActionProperties.LeadSource), DynamicsSchema.LEAD_SOURCE_CODE)]
    [InlineData(nameof(SyncContactToDynamicsActionProperties.Rating), DynamicsSchema.LEAD_QUALITY_CODE)]
    public async Task Build_DropdownOptions_PreservesLabelsValuesAndMappings(string propertyName, string attributeName)
    {
        var property = typeof(SyncContactToDynamicsActionProperties).GetProperty(propertyName)!;
        var dropdown = property.GetCustomAttribute<DropDownComponentAttribute>()!;
        var services = new ServiceCollection();
        services.AddTrainingGuidesAdminServices();
        using var serviceProvider = services.BuildServiceProvider();
        var provider = Assert.IsAssignableFrom<IDropDownOptionsProvider>(serviceProvider.GetRequiredService(dropdown.DataProviderType));
        var options = (await provider.GetOptionItems()).ToArray();
        (string Value, string Label, int Code)[] expected = propertyName == nameof(SyncContactToDynamicsActionProperties.LeadSource)
            ? [
                ("web", "Web", 8),
                ("advertisement", "Advertisement", 1),
                ("employee-referral", "Employee referral", 2),
                ("external-referral", "External referral", 3),
                ("partner", "Partner", 4),
                ("public-relations", "Public relations", 5),
                ("seminar", "Seminar", 6),
                ("trade-show", "Trade show", 7),
                ("word-of-mouth", "Word of mouth", 9),
                ("other", "Other", 10),
            ]
            : [
                ("hot", "Hot", 1),
                ("warm", "Warm", 2),
                ("cold", "Cold", 3),
            ];

        Assert.Equal(expected.Select(static option => (option.Value, option.Label)), options.Select(static option => (option.Value, option.Text)));
        foreach (var (Value, Label, Code) in expected)
        {
            var properties = new SyncContactToDynamicsActionProperties();
            property.SetValue(properties, Value);

            var record = DynamicsRecordBuilder.Build(Subject(new CrmContactProfile("Jane", "Doe", "jane@example.com")), properties);

            Assert.Equal(Code, record.Attributes[attributeName]);
        }
    }


    [Theory]
    [InlineData(nameof(SyncContactToDynamicsActionProperties.LeadSource), "unknown")]
    [InlineData(nameof(SyncContactToDynamicsActionProperties.LeadSource), "")]
    [InlineData(nameof(SyncContactToDynamicsActionProperties.LeadSource), null)]
    [InlineData(nameof(SyncContactToDynamicsActionProperties.Rating), "unknown")]
    [InlineData(nameof(SyncContactToDynamicsActionProperties.Rating), "")]
    [InlineData(nameof(SyncContactToDynamicsActionProperties.Rating), null)]
    public void Build_UnknownOption_Throws(string propertyName, string? codeName)
    {
        var properties = new SyncContactToDynamicsActionProperties();
        typeof(SyncContactToDynamicsActionProperties).GetProperty(propertyName)!.SetValue(properties, codeName);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            DynamicsRecordBuilder.Build(Subject(new CrmContactProfile("Jane", "Doe", "jane@example.com")), properties));

        Assert.Contains(propertyName, exception.Message);
        Assert.Contains(codeName ?? "(null)", exception.Message);
    }


    [Fact]
    public void Build_Contact_DoesNotRequireLeadRating()
    {
        var properties = new SyncContactToDynamicsActionProperties
        {
            RecordType = SyncContactToDynamicsActionProperties.RECORD_TYPE_CONTACT,
            Rating = "unknown",
            LeadSource = "employee-referral",
        };

        var record = DynamicsRecordBuilder.Build(Subject(new CrmContactProfile("Jane", "Doe", "jane@example.com")), properties);

        Assert.Equal(2, record.Attributes[DynamicsSchema.LEAD_SOURCE_CODE]);
        Assert.DoesNotContain(DynamicsSchema.LEAD_QUALITY_CODE, record.Attributes.Keys);
    }


    [Fact]
    public void MatchKeys_MatchOnEmailOrPhone_AddsTidiedMobileNumber()
    {
        var keys = DynamicsRecordBuilder.MatchKeys(
            new CrmContactProfile("Jane", "Doe", "jane@example.com", ContactMobilePhone: "555 123 4567"),
            new SyncContactToDynamicsActionProperties { MatchOn = SyncContactToDynamicsActionProperties.MATCH_ON_EMAIL_OR_PHONE });

        Assert.Equal(
            [
                new CrmMatchKey("emailaddress1", "jane@example.com"),
                new CrmMatchKey("mobilephone", "+1 (555) 123-4567"),
            ],
            keys);
    }


    private static CrmSyncSubject Subject(CrmContactProfile contact) => new(
        Contact: contact,
        FormDisplayName: "Nature spotlight",
        SubmittedOn: null,
        FormAnswers: [],
        ActivitySummary: null,
        HasMarketingConsent: true)
    {
        PreparedOn = new DateTime(2026, 11, 30),
    };
}
