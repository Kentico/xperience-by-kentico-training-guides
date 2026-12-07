using Kentico.Content.Web.Mvc;
using Kentico.Forms.Web.Mvc;

namespace TrainingGuides.Web.Features.Forms;

/// <summary>
/// Maps the markup of Kentico's checkbox and radio button fields to Bootstrap's form-check classes.
/// </summary>
public static class FormCheckFieldMarkup
{
    private const string CLASS_ATTRIBUTE = "class";

    /// <summary>
    /// Checks whether a form component renders checkboxes or radio buttons.
    /// </summary>
    /// <param name="componentIdentifier">Identifier of the form component that renders the field.</param>
    public static bool AppliesTo(string componentIdentifier) =>
        componentIdentifier is CheckBoxComponent.IDENTIFIER
            or ConsentAgreementComponent.IDENTIFIER
            or MultipleChoiceComponent.IDENTIFIER
            or RadioButtonsComponent.IDENTIFIER;

    /// <summary>
    /// Adds Bootstrap's form-check classes to the rendering configuration of a checkbox or radio button field.
    /// </summary>
    /// <param name="configuration">The rendering configuration of the field being rendered.</param>
    /// <param name="componentIdentifier">Identifier of the form component that renders the field.</param>
    /// <param name="checkboxText">The Text property of a single checkbox field, which Kentico shows next to the box.</param>
    public static void Apply(FormFieldRenderingConfiguration configuration, string componentIdentifier, string? checkboxText = null)
    {
        // The Form widget gives every input form-control, which Bootstrap intends for text-like inputs only.
        // On a checkbox or radio button it draws a full-width empty box, so it is replaced, not just extended.
        RemoveClass(configuration.EditorHtmlAttributes, "form-control");
        AddClass(configuration.EditorHtmlAttributes, "form-check-input");

        // Bootstrap's .form-check .form-check-input rules reach the inputs through Kentico's <span> elements.
        // Fields rendered outside the Form widget have no wrapper by default, so one is added for them.
        configuration.ComponentWrapperConfiguration ??= new ElementRenderingConfiguration { ElementName = "div" };
        AddClass(configuration.ComponentWrapperConfiguration.HtmlAttributes, "form-check");

        if (HasTextNextToBox(componentIdentifier, checkboxText))
        {
            // The text next to the box already labels it, so the field caption stays for screen readers only
            AddClass(configuration.LabelHtmlAttributes, "visually-hidden");
        }
    }

    // A consent agreement always shows its consent text next to the box; a single checkbox shows its Text property when it's filled.
    // Checkbox and radio button lists keep the caption visible as the question their options answer.
    private static bool HasTextNextToBox(string componentIdentifier, string? checkboxText) =>
        componentIdentifier == ConsentAgreementComponent.IDENTIFIER
        || (componentIdentifier == CheckBoxComponent.IDENTIFIER && !string.IsNullOrWhiteSpace(checkboxText));

    // Appends a class to the existing ones, like the examples in Kentico's form widget customization docs
    private static void AddClass(IDictionary<string, object> attributes, string cssClass) =>
        attributes[CLASS_ATTRIBUTE] = attributes.TryGetValue(CLASS_ATTRIBUTE, out object? current) && !string.IsNullOrWhiteSpace(current?.ToString())
            ? $"{current} {cssClass}"
            : cssClass;

    private static void RemoveClass(IDictionary<string, object> attributes, string cssClass)
    {
        if (attributes.TryGetValue(CLASS_ATTRIBUTE, out object? current))
        {
            var remainingClasses = (current?.ToString() ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(existing => existing != cssClass);

            attributes[CLASS_ATTRIBUTE] = string.Join(' ', remainingClasses);
        }
    }
}
