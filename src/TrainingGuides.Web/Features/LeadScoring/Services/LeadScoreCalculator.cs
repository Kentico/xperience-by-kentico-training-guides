using TrainingGuides.Web.Features.LeadScoring.Shared;

namespace TrainingGuides.Web.Features.LeadScoring.Services;

/// <summary>
/// Works out a lead tier from a score.
/// </summary>
/// <remarks>
/// Deliberately a plain class: no Kentico types, no database, no injected services.
/// Everything that needs the database lives in <see cref="LeadScoringService"/>.
/// That split is what makes the scoring rules testable at all in this project.
/// </remarks>
public class LeadScoreCalculator : ILeadScoreCalculator
{
    /// <inheritdoc />
    public LeadTier GetTier(int score, int warmThreshold, int hotThreshold)
    {
        // A misconfigured pair of thresholds should not silently invert the tiers,
        // so treat the lower of the two as Warm whichever way round they arrive.
        int warm = Math.Min(warmThreshold, hotThreshold);
        int hot = Math.Max(warmThreshold, hotThreshold);

        if (score >= hot)
        {
            return LeadTier.Hot;
        }

        return score >= warm
            ? LeadTier.Warm
            : LeadTier.Cold;
    }

    /// <inheritdoc />
    public LeadScoreChange ApplyPoints(int currentScore, int points, int warmThreshold, int hotThreshold)
    {
        int newScore = currentScore + points;

        return new LeadScoreChange(
            PreviousScore: currentScore,
            NewScore: newScore,
            PreviousTier: GetTier(currentScore, warmThreshold, hotThreshold),
            NewTier: GetTier(newScore, warmThreshold, hotThreshold));
    }
}
