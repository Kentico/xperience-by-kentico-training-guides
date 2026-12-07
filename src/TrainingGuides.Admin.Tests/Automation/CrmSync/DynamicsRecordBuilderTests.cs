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
