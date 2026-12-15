using TrainingGuides.Admin.Automation.CrmSync;

namespace TrainingGuides.Admin.Tests.Automation.CrmSync;

public class ContactFieldValueTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ToText_EmptyOrWhitespace_ReturnsNull(string? value) =>
        Assert.Null(ContactFieldValue.ToText(value));
}
