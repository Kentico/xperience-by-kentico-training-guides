using System.Globalization;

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


    [Fact]
    public void ToText_Text_IsTrimmed() =>
        Assert.Equal("Nature spotlight", ContactFieldValue.ToText("  Nature spotlight "));


    [Fact]
    public void ToText_Date_UsesRoundTripFormat() =>
        Assert.Equal("2026-11-30T08:15:00.0000000Z",
            ContactFieldValue.ToText(new DateTime(2026, 11, 30, 8, 15, 0, DateTimeKind.Utc)));


    [Fact]
    public void ToText_Decimal_IgnoresCurrentCulture()
    {
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");

        try
        {
            Assert.Equal("12.5", ContactFieldValue.ToText(12.5m));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
