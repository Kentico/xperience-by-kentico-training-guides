using CMS.Automation;
using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace TrainingGuides.Web.Features.LeadScoring.Automation;

/// <summary>
/// What a marketer fills in on the "Lead tier changed" step.
/// </summary>
public class TierChangedConditionProperties : IAutomationConditionProperties
{
    /// <summary>
    /// Look only at the scoring step immediately before this one.
    /// </summary>
    public const string SCOPE_LAST_STEP = "last-step";

    /// <summary>
    /// Look at every scoring step that has run in this process.
    /// </summary>
    public const string SCOPE_WHOLE_PROCESS = "whole-process";

    /// <summary>
    /// Which scoring steps the question covers.
    /// </summary>
    /// <remarks>
    /// Defaults to the previous step, which is right for the common shape of score,
    /// check, react. A process with several scoring steps in a row before one check
    /// needs the whole process, otherwise a crossing made by an earlier step is not
    /// what this step is looking at.
    /// </remarks>
    [DropDownComponent(
        Label = "Compare against",
        Order = 10,
        Options = $"{SCOPE_LAST_STEP};The scoring step before this one\n"
            + $"{SCOPE_WHOLE_PROCESS};Everything scored so far in this process",
        ExplanationText = "Use the whole process when several scoring steps run before this check, "
            + "so a tier crossing made by the first of them is not missed.")]
    public string Scope { get; set; } = SCOPE_LAST_STEP;

    /// <summary>
    /// When true, the step only follows the true branch for contacts moving to a
    /// warmer tier, not for those falling back.
    /// </summary>
    /// <remarks>
    /// Both directions are worth reacting to. Sales want to hear about a lead turning
    /// Hot; a marketer may want to hear about one going cold. Leaving this as a choice
    /// keeps the step useful for both.
    /// </remarks>
    [CheckBoxComponent(
        Label = "Only when the contact moves up",
        Order = 20)]
    public bool OnlyWhenImproved { get; set; } = true;
}
