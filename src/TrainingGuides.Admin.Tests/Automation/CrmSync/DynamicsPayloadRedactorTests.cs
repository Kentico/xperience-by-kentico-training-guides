using TrainingGuides.Admin.Automation.CrmSync;

namespace TrainingGuides.Admin.Tests.Automation.CrmSync;

public class DynamicsPayloadRedactorTests
{
    [Fact]
    public void Redact_ContactDetails_HidesValueButKeepsLength()
    {
        var record = new DynamicsRecord("lead", "leads", new Dictionary<string, object?>
        {
            ["tg_contactdetails"] = "Interest: Nature spotlight",
        });

        string json = DynamicsPayloadRedactor.Redact(record);

        Assert.DoesNotContain("Nature spotlight", json);
        Assert.Contains("redacted: 26 chars", json);
    }


    [Fact]
    public void Redact_OptionSetCode_IsKeptAsIs()
    {
        var record = new DynamicsRecord("lead", "leads", new Dictionary<string, object?>
        {
            ["leadsourcecode"] = 8,
        });

        string json = DynamicsPayloadRedactor.Redact(record);

        Assert.Contains("\"leadsourcecode\": 8", json);
    }


    [Theory]
    [InlineData("emailaddress1", "jane@example.com")]
    [InlineData("firstname", "Jane")]
    [InlineData("mobilephone", "+1 (555) 123-4567")]
    [InlineData("description", "Call Jane after 5pm")]
    public void Redact_PersonalAttribute_HidesValue(string attribute, string value)
    {
        var record = new DynamicsRecord("lead", "leads", new Dictionary<string, object?> { [attribute] = value });

        string json = DynamicsPayloadRedactor.Redact(record);

        Assert.DoesNotContain(value, json);
        Assert.Contains($"redacted: {value.Length} chars", json);
    }
}
