using CMS.Automation;
using CMS.OnlineForms;
using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

namespace TrainingGuides.Admin.Automation.FormSubmissionLegitimateInterestTrigger;

/// <summary>
/// Settings of <see cref="FormSubmissionLegitimateInterestTrigger"/>. The Automation builder renders this class as the
/// trigger's settings form, where marketers select the forms that start the process.
/// </summary>
public class FormSubmissionLegitimateInterestTriggerProperties : IAutomationTriggerProperties
{
    /// <summary>
    /// Forms that start the process. <c>MaximumItems = 0</c> allows selecting any number of forms.
    /// </summary>
    [ObjectSelectorComponent(
        BizFormInfo.OBJECT_TYPE,
        Label = "Forms",
        ExplanationText = "Submitting any of the selected forms starts the process, also for visitors without tracking consent.",
        Order = 10,
        MaximumItems = 0)]
    [RequiredValidationRule]
    public IEnumerable<ObjectRelatedItem> Forms { get; set; } = [];
}
