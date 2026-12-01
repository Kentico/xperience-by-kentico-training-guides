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
    public void Build_WithoutContactFields_LeavesContactDetailsOut()
    {
        var record = DynamicsRecordBuilder.Build(
            Subject(new CrmContactProfile("Jane", "Doe", "jane@example.com")),
            new SyncContactToDynamicsActionProperties());

        Assert.False(record.Attributes.ContainsKey("tg_contactdetails"));
    }


    [Fact]
    public void MatchKeys_MatchOnEmail_UsesEmailOnly()
    {
        var keys = DynamicsRecordBuilder.MatchKeys(
            new CrmContactProfile("Jane", "Doe", " Jane@Example.com ", ContactMobilePhone: "555 123 4567"),
            new SyncContactToDynamicsActionProperties { MatchOn = SyncContactToDynamicsActionProperties.MATCH_ON_EMAIL });

        var key = Assert.Single(keys);
        Assert.Equal(new CrmMatchKey("emailaddress1", "jane@example.com"), key);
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


    [Fact]
    public void MatchKeys_MatchOnEmailOrPhone_WithoutMobileNumber_UsesEmailOnly()
    {
        var keys = DynamicsRecordBuilder.MatchKeys(
            new CrmContactProfile("Jane", "Doe", "jane@example.com"),
            new SyncContactToDynamicsActionProperties { MatchOn = SyncContactToDynamicsActionProperties.MATCH_ON_EMAIL_OR_PHONE });

        Assert.Single(keys);
    }


    [Fact]
    public void MatchKeys_TidyingOff_MatchesOnTheMobileNumberAsSent()
    {
        var contact = new CrmContactProfile("Jane", "Doe", "jane@example.com", ContactMobilePhone: "555 123 4567");
        var properties = new SyncContactToDynamicsActionProperties
        {
            MatchOn = SyncContactToDynamicsActionProperties.MATCH_ON_EMAIL_OR_PHONE,
            TidyUpValues = false,
        };

        var keys = DynamicsRecordBuilder.MatchKeys(contact, properties);
        var record = DynamicsRecordBuilder.Build(Subject(contact), properties);

        Assert.Equal(record.Attributes["mobilephone"], keys[1].Value);
    }


    [Fact]
    public void Build_NoConsentAndMarkDoNotBulkEmail_SetsDoNotBulkEmail()
    {
        var subject = Subject(new CrmContactProfile("Jane", "Doe", "jane@example.com")) with { HasMarketingConsent = false };

        var record = DynamicsRecordBuilder.Build(subject, new SyncContactToDynamicsActionProperties
        {
            RequireMarketingConsent = false,
            MarkDoNotBulkEmailWithoutConsent = true,
        });

        Assert.Equal(true, record.Attributes["donotbulkemail"]);
    }


    [Fact]
    public void Build_TopicPlaceholders_AreFilledFromTheSubject()
    {
        var record = DynamicsRecordBuilder.Build(
            Subject(new CrmContactProfile("jane", "doe", "jane@example.com")),
            new SyncContactToDynamicsActionProperties { Topic = "{FormName} - {ContactName} - {Unknown}" });

        Assert.Equal("Nature spotlight - Jane Doe - {Unknown}", record.Attributes["subject"]);
    }


    [Fact]
    public void Build_SubmittedOnPlaceholderWithoutSubmission_UsesPreparedOn()
    {
        var subject = Subject(new CrmContactProfile("Jane", "Doe", "jane@example.com")) with
        {
            PreparedOn = new DateTime(2026, 12, 1),
        };

        var record = DynamicsRecordBuilder.Build(subject, new SyncContactToDynamicsActionProperties { Topic = "Enquiry of {SubmittedOn}" });

        Assert.Equal("Enquiry of 1 December 2026", record.Attributes["subject"]);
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
