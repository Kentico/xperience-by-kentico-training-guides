using Kentico.Forms.Web.Mvc;
using TrainingGuides.Web.Features.Forms;
using Xunit;

namespace TrainingGuides.Web.Tests.Features.Forms;

public class CheckboxFieldMarkupTests
{
    [Theory]
    [InlineData(CheckBoxComponent.IDENTIFIER)]
    [InlineData(ConsentAgreementComponent.IDENTIFIER)]
    public void AppliesTo_CheckboxComponent_ReturnsTrue(string componentIdentifier) =>
        Assert.True(CheckboxFieldMarkup.AppliesTo(componentIdentifier));

    [Theory]
    [InlineData(TextInputComponent.IDENTIFIER)]
    [InlineData(DropDownComponent.IDENTIFIER)]
    public void AppliesTo_OtherComponent_ReturnsFalse(string componentIdentifier) =>
        Assert.False(CheckboxFieldMarkup.AppliesTo(componentIdentifier));

    [Fact]
    public void Apply_KenticoWidgetDefaults_SetsBootstrapCheckboxClasses()
    {
        var configuration = KenticoWidgetDefaults();

        CheckboxFieldMarkup.Apply(configuration);

        Assert.Equal("form-check-input", configuration.EditorHtmlAttributes["class"]);
        Assert.Equal("editing-form-control-nested-control form-check", configuration.ComponentWrapperConfiguration.HtmlAttributes["class"]);
        Assert.Equal("control-label visually-hidden", configuration.LabelHtmlAttributes["class"]);
    }

    [Fact]
    public void Apply_InputWithOtherClasses_KeepsThem()
    {
        var configuration = KenticoWidgetDefaults();
        configuration.EditorHtmlAttributes["class"] = "form-control tracked-input";

        CheckboxFieldMarkup.Apply(configuration);

        string[] classes = configuration.EditorHtmlAttributes["class"].ToString()!.Split(' ');
        Assert.Equal(["form-check-input", "tracked-input"], classes.Order());
    }

    // FormFieldRenderingConfiguration.Default, used when fields render outside the Form widget, has no component wrapper
    [Fact]
    public void Apply_NoComponentWrapper_AddsCheckboxWrapper()
    {
        var configuration = KenticoWidgetDefaults();
        configuration.ComponentWrapperConfiguration = null;

        CheckboxFieldMarkup.Apply(configuration);

        Assert.Equal("div", configuration.ComponentWrapperConfiguration.ElementName);
        Assert.Equal("form-check", configuration.ComponentWrapperConfiguration.HtmlAttributes["class"]);
    }

    // The classes Kentico's Form widget gives every field by default (FormFieldRenderingConfiguration.Widget)
    private static FormFieldRenderingConfiguration KenticoWidgetDefaults() => new()
    {
        LabelHtmlAttributes = { ["class"] = "control-label" },
        EditorHtmlAttributes = { ["class"] = "form-control" },
        ComponentWrapperConfiguration = new ElementRenderingConfiguration
        {
            ElementName = "div",
            HtmlAttributes = { ["class"] = "editing-form-control-nested-control" }
        }
    };
}
