using TrainingGuides.Web.Features.LeadScoring.Shared;

namespace TrainingGuides.Web.Features.LeadScoring.Services;

/// <summary>
/// The result of adding points to a contact's score.
/// </summary>
/// <param name="PreviousScore">The score before the points were added.</param>
/// <param name="NewScore">The score after the points were added.</param>
/// <param name="PreviousTier">The tier the contact was in before.</param>
/// <param name="NewTier">The tier the contact is in now.</param>
public readonly record struct LeadScoreChange(
    int PreviousScore,
    int NewScore,
    LeadTier PreviousTier,
    LeadTier NewTier)
{
    /// <summary>
    /// True when the contact moved to a different tier.
    /// </summary>
    /// <remarks>
    /// This is what decides whether sales hear about a lead. Without it, a contact
    /// already above the threshold would trigger a notification on every single
    /// scoring event rather than once, when they crossed.
    /// </remarks>
    public bool TierChanged => PreviousTier != NewTier;

    /// <summary>
    /// True when the contact moved to a warmer tier. A contact can also move back
    /// down, for example if a rule awards negative points.
    /// </summary>
    public bool TierImproved => NewTier > PreviousTier;
}
