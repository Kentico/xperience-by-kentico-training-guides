using TrainingGuides.Web.Features.LeadScoring.Shared;

namespace TrainingGuides.Web.Features.LeadScoring.Automation;

/// <summary>
/// What one "Adjust lead score" step did.
/// </summary>
/// <remarks>
/// A plain class with settable properties rather than a record, because instances of
/// this type are serialized to JSON and read back by the automation engine.
/// </remarks>
public class LeadScoreStepResult
{
    /// <summary>
    /// The contact's score before this step ran.
    /// </summary>
    public int PreviousScore { get; set; }

    /// <summary>
    /// The contact's score after this step ran.
    /// </summary>
    public int NewScore { get; set; }

    /// <summary>
    /// The tier the contact was in before this step ran.
    /// </summary>
    public LeadTier PreviousTier { get; set; }

    /// <summary>
    /// The tier the contact is in after this step ran.
    /// </summary>
    public LeadTier NewTier { get; set; }

    /// <summary>
    /// True when this step alone moved the contact to a different tier.
    /// </summary>
    public bool TierChanged => PreviousTier != NewTier;
}
