using TrainingGuides.Admin.Automation.CrmSync;

namespace TrainingGuides.Admin.Tests.Automation.CrmSync;

public class DynamicsPayloadRedactorTests
{
    [Theory]
    [InlineData("emailaddress1", "jane@example.com")]
    [InlineData("mobilephone", "+1 (555) 123-4567")]
    [InlineData("tg_contactdetails", "Interest: Nature spotlight")]
    public void Redact_PersonalAttribute_HidesValueButKeepsLength(string attribute, string value)
    {
        var record = new DynamicsRecord("lead", "leads", new Dictionary<string, object?> { [attribute] = value });

        string json = DynamicsPayloadRedactor.Redact(record);

        Assert.DoesNotContain(value, json);
        Assert.Contains($"redacted: {value.Length} chars", json);
    }
}
