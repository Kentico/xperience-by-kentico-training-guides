using Kentico.Forms.Web.Mvc;

namespace TrainingGuides.Web.Features.Forms;

/// <summary>
/// Maps the markup of Kentico's checkbox fields to Bootstrap's checkbox classes.
/// </summary>
public static class CheckboxFieldMarkup
{
    private const string CLASS_ATTRIBUTE = "class";

    /// <summary>
    /// Checks whether a form component renders a single checkbox.
    /// </summary>
    /// <param name="componentIdentifier">Identifier of the form component that renders the field.</param>
    public static bool AppliesTo(string componentIdentifier) =>
        componentIdentifier is CheckBoxComponent.IDENTIFIER or ConsentAgreementComponent.IDENTIFIER;

    /// <summary>
    /// Adds Bootstrap's checkbox classes to the rendering configuration of a checkbox field.
    /// </summary>
    /// <param name="configuration">The rendering configuration of the field being rendered.</param>
    public static void Apply(FormFieldRenderingConfiguration configuration)
    {
        // The Form widget gives every input form-control, which Bootstrap intends for text-like inputs only.
        // On a checkbox it draws a full-width empty box, so it is replaced, not just extended.
        RemoveClass(configuration.EditorHtmlAttributes, "form-control");
        AddClass(configuration.EditorHtmlAttributes, "form-check-input");

        // Bootstrap's .form-check .form-check-input rules reach the input through Kentico's <span class="ktc-checkbox">.
        // Fields rendered outside the Form widget have no wrapper by default, so one is added for them.
        configuration.ComponentWrapperConfiguration ??= new ElementRenderingConfiguration { ElementName = "div" };
        AddClass(configuration.ComponentWrapperConfiguration.HtmlAttributes, "form-check");

        // The text next to the checkbox already labels it, so the field caption stays for screen readers only
        AddClass(configuration.LabelHtmlAttributes, "visually-hidden");
    }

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
