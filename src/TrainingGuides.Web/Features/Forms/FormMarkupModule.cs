using CMS;
using CMS.Core;
using CMS.DataEngine;
using Kentico.Forms.Web.Mvc;
using TrainingGuides.Web.Features.Forms;

// Registers the custom module into the system
[assembly: RegisterModule(typeof(FormMarkupModule))]

namespace TrainingGuides.Web.Features.Forms;

/// <summary>
/// Adapts the markup of fields in forms placed with the Form widget to the site's Bootstrap styles.
/// </summary>
public class FormMarkupModule : Module
{
    public FormMarkupModule() : base(nameof(FormMarkupModule)) { }

    // Contains initialization code that is executed when the application starts
    protected override void OnInit(ModuleInitParameters parameters)
    {
        base.OnInit(parameters);

        // Runs for every field of a form rendered by the Form widget
        FormFieldRenderingConfiguration.GetConfiguration.Execute += AdaptFieldMarkup;
    }

    private static void AdaptFieldMarkup(object? sender, GetFormFieldRenderingConfigurationEventArgs e)
    {
        // Checks the field type first, because reading e.Configuration creates this field's own copy of the configuration
        string componentIdentifier = e.FormComponent.Definition.Identifier;

        // Checks the field type first, because reading e.Configuration creates this field's own copy of the configuration
        if (FormCheckFieldMarkup.AppliesTo(componentIdentifier))
        {
            // A single checkbox shows its Text property next to the box
            string? checkboxText = (e.FormComponent as CheckBoxComponent)?.Properties.Text;

            FormCheckFieldMarkup.Apply(e.Configuration, componentIdentifier, checkboxText);
        }
    }
}
