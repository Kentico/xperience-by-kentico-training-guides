using CMS.Automation;
using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace TrainingGuides.Web.Features.LeadScoring.Automation;

/// <summary>
/// What a marketer fills in on the "Contact field changed" trigger.
/// </summary>
public class ContactFieldChangedTriggerProperties : IAutomationTriggerProperties
{
    /// <summary>
    /// Database column name of the contact field to watch.
    /// </summary>
    /// <remarks>
    /// A plain text box, which is poor for a marketer: a typo here produces a process
    /// that looks correct in Automation Builder and never starts. A real implementation
    /// would offer a field selector, and that is perfectly buildable — an
    /// <c>IGeneralSelectorDataProvider</c> over
    /// <c>FormHelper.GetFormInfo("OM.Contact").GetFields(...)</c>. The Contact edit
    /// form does not gate what such a list can show; it only supplies the captions.
    /// Left as a text box here so the trigger stays the smallest thing that works, and
    /// so the cost of that choice is visible to anyone reading the guide.
    /// </remarks>
    [TextInputComponent(
        Label = "Contact field",
        ExplanationText = "Column name of the field to watch, for example TrainingGuidesContactFavoriteCoffee.",
        Order = 10)]
    public string FieldName { get; set; } = string.Empty;

    /// <summary>
    /// The value the field must hold after the change for the process to start.
    /// </summary>
    [TextInputComponent(
        Label = "New value",
        ExplanationText = "The process starts only when the field changed and now holds this value. Case is ignored.",
        Order = 20)]
    public string ExpectedValue { get; set; } = string.Empty;
}
