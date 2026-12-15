using Kentico.Content.Web.Mvc;
using Kentico.Forms.Web.Mvc;
using TrainingGuides.Web.Features.Forms;
using Xunit;

namespace TrainingGuides.Web.Tests.Features.Forms;

public class FormCheckFieldMarkupTests
{
    [Theory]
    [InlineData(CheckBoxComponent.IDENTIFIER)]
    [InlineData(ConsentAgreementComponent.IDENTIFIER)]
    [InlineData(MultipleChoiceComponent.IDENTIFIER)]
    [InlineData(RadioButtonsComponent.IDENTIFIER)]
    public void AppliesTo_CheckboxOrRadioComponent_ReturnsTrue(string componentIdentifier) =>
        Assert.True(FormCheckFieldMarkup.AppliesTo(componentIdentifier));

    [Theory]
    [InlineData(TextInputComponent.IDENTIFIER)]
    [InlineData(DropDownComponent.IDENTIFIER)]
    public void AppliesTo_OtherComponent_ReturnsFalse(string componentIdentifier) =>
        Assert.False(FormCheckFieldMarkup.AppliesTo(componentIdentifier));

    [Fact]
    public void Apply_KenticoWidgetDefaults_SetsBootstrapFormCheckClasses()
    {
        var configuration = KenticoWidgetDefaults();

        FormCheckFieldMarkup.Apply(configuration, MultipleChoiceComponent.IDENTIFIER);

        Assert.Equal("form-check-input", configuration.EditorHtmlAttributes["class"]);
        Assert.Equal("editing-form-control-nested-control form-check", configuration.ComponentWrapperConfiguration.HtmlAttributes["class"]);
    }

    [Fact]
    public void Apply_InputWithOtherClasses_KeepsThem()
    {
        var configuration = KenticoWidgetDefaults();
        configuration.EditorHtmlAttributes["class"] = "form-control tracked-input";

        FormCheckFieldMarkup.Apply(configuration, ConsentAgreementComponent.IDENTIFIER);

        string[] classes = configuration.EditorHtmlAttributes["class"].ToString()!.Split(' ');
        Assert.Equal(["form-check-input", "tracked-input"], classes.Order());
    }

    // FormFieldRenderingConfiguration.Default, used when fields render outside the Form widget, has no component wrapper
    [Fact]
    public void Apply_NoComponentWrapper_AddsFormCheckWrapper()
    {
        var configuration = KenticoWidgetDefaults();
        configuration.ComponentWrapperConfiguration = null;

        FormCheckFieldMarkup.Apply(configuration, ConsentAgreementComponent.IDENTIFIER);

        Assert.NotNull(configuration.ComponentWrapperConfiguration);
        Assert.Equal("div", configuration.ComponentWrapperConfiguration.ElementName);
        Assert.Equal("form-check", configuration.ComponentWrapperConfiguration.HtmlAttributes["class"]);
    }

    // The text shown next to the box labels a consent agreement always, and a single checkbox only when its Text is filled
    [Theory]
    [InlineData(ConsentAgreementComponent.IDENTIFIER, null)]
    [InlineData(CheckBoxComponent.IDENTIFIER, "Send me a copy of my message")]
    public void Apply_CheckboxWithVisibleText_HidesCaptionVisually(string componentIdentifier, string? checkboxText)
    {
        var configuration = KenticoWidgetDefaults();

        FormCheckFieldMarkup.Apply(configuration, componentIdentifier, checkboxText);

        Assert.Equal("control-label visually-hidden", configuration.LabelHtmlAttributes["class"]);
    }

    // The caption is the only visible label of an empty single checkbox, and the question of a checkbox or radio list
    [Theory]
    [InlineData(CheckBoxComponent.IDENTIFIER, null)]
    [InlineData(CheckBoxComponent.IDENTIFIER, " ")]
    [InlineData(MultipleChoiceComponent.IDENTIFIER, null)]
    [InlineData(RadioButtonsComponent.IDENTIFIER, null)]
    public void Apply_FieldWithoutOwnText_KeepsCaptionVisible(string componentIdentifier, string? checkboxText)
    {
        var configuration = KenticoWidgetDefaults();

        FormCheckFieldMarkup.Apply(configuration, componentIdentifier, checkboxText);

        Assert.Equal("control-label", configuration.LabelHtmlAttributes["class"]);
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
