using CMS.Automation;
using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace TrainingGuides.Web.Features.LeadScoring.Automation;

/// <summary>
/// What a marketer fills in on the "Adjust lead score" step.
/// </summary>
public class AdjustLeadScoreProperties : IAutomationActionProperties
{
    /// <summary>
    /// Points to add to the contact's score. Negative values take points away.
    /// </summary>
    /// <remarks>
    /// Deliberately not constrained to positive numbers. Taking points away is how a
    /// marketer handles a signal that should count against a lead, and it is also the
    /// only way to undo an award in this version, since there is no score history.
    /// </remarks>
    [NumberInputComponent(
        Label = "Points",
        ExplanationText = "Added to the contact's lead score. Use a negative number to subtract.",
        Order = 10)]
    public int Points { get; set; } = 10;
}
