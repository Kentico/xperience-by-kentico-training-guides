using CMS.Automation;

namespace TrainingGuides.Admin.Automation.FormSubmissionLegitimateInterestTrigger;

/// <summary>
/// Data passed with <see cref="FormSubmissionLegitimateInterestTrigger"/>, describing the submission that started the process.
/// </summary>
/// <remarks>
/// The data is stored in the automation trigger queue, so it contains IDs only and no personal data.
/// When a process needs the submitted values, load the form record by <see cref="BizFormItemID"/>.
/// </remarks>
public sealed class FormSubmissionLegitimateInterestTriggerData : IAutomationTriggerData
{
    /// <summary>
    /// Unique identifier of the data type. It is stored with queued triggers, so it must never change.
    /// </summary>
    public string Identifier => "TrainingGuides.FormSubmissionLegitimateInterestTriggerData";


    /// <summary>
    /// ID of the submitted form.
    /// </summary>
    public int FormID { get; init; }


    /// <summary>
    /// ID of the submitted form record, or zero when the activity does not carry it.
    /// </summary>
    public int BizFormItemID { get; init; }


    /// <summary>
    /// ID of the logged form submission activity.
    /// </summary>
    public int ActivityID { get; init; }


    /// <summary>
    /// Time when the submission was logged.
    /// </summary>
    public DateTime Occurred { get; init; }
}
