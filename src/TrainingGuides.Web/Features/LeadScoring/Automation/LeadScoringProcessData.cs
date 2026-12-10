using CMS.Automation;

namespace TrainingGuides.Web.Features.LeadScoring.Automation;

/// <summary>
/// The record of every scoring step that has run in one automation process.
/// </summary>
/// <remarks>
/// <para>
/// This is what makes "tell sales once" possible. A step that only looked at the
/// contact's current score could not tell the difference between a contact who has
/// just become Hot and one who has been Hot for a month, so it would fire on every
/// scoring event.
/// </para>
/// <para>
/// It is a list rather than a single result because every step in a process shares one
/// slot per process data type: a second step storing the same type overwrites whatever
/// the first one left. A marketer who puts two scoring steps in one process — "+10 for
/// the form, +5 if they ticked the box" — would otherwise lose the first step's tier
/// crossing silently, and the activity would never be logged. Appending keeps both.
/// </para>
/// </remarks>
public class LeadScoringProcessData : IAutomationProcessData
{
    /// <summary>
    /// Stable identifier for this payload type.
    /// </summary>
    /// <remarks>
    /// Note that this is static. The equivalent on <see cref="IAutomationTriggerData"/>
    /// is an instance property. The two interfaces look alike and differ here.
    /// </remarks>
    public static string Identifier => "TrainingGuides.LeadScoringProcessData";

    /// <summary>
    /// One entry per scoring step that has run in this process, oldest first.
    /// </summary>
    public List<LeadScoreStepResult> Changes { get; set; } = [];

    /// <summary>
    /// What the most recent scoring step did, or null when none has run.
    /// </summary>
    /// <remarks>
    /// A method rather than a property so that it stays out of the stored JSON.
    /// </remarks>
    public LeadScoreStepResult? GetLatestChange() =>
        Changes.Count > 0 ? Changes[^1] : null;

    /// <summary>
    /// True when the most recent scoring step alone moved the contact to a new tier.
    /// </summary>
    public bool TierChangedInLastStep() =>
        GetLatestChange()?.TierChanged ?? false;

    /// <summary>
    /// True when the contact is in a different tier than when the first scoring step
    /// of this process ran.
    /// </summary>
    /// <remarks>
    /// Two steps that each move the contact and then move it back count as no change,
    /// which is the honest answer to "did this process change anything".
    /// </remarks>
    public bool TierChangedInProcess() =>
        Changes.Count > 0 && Changes[0].PreviousTier != Changes[^1].NewTier;

    /// <summary>
    /// The tier the contact was in before the scoring step the given scope refers to.
    /// </summary>
    public Shared.LeadTier? TierBefore(bool wholeProcess) =>
        Changes.Count == 0
            ? null
            : wholeProcess ? Changes[0].PreviousTier : Changes[^1].PreviousTier;

    /// <summary>
    /// The tier the contact is in now, as recorded by the last scoring step.
    /// </summary>
    public Shared.LeadTier? TierAfter() =>
        GetLatestChange()?.NewTier;
}
