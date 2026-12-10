using TrainingGuides.Web.Features.LeadScoring.Shared;

namespace TrainingGuides.Web.Features.LeadScoring.Services;

/// <summary>
/// Works out a lead tier from a score. Holds no state and touches no database.
/// </summary>
/// <remarks>
/// This interface exists so the scoring rules can be unit tested. Nothing here may
/// take a Kentico type as a parameter or return one — see
/// TrainingGuides.Web.Tests, where the one service that touches ContactInfo has its
/// tests commented out because AbstractInfoBase cannot be faked.
/// </remarks>
public interface ILeadScoreCalculator
{
    /// <summary>
    /// Returns the tier a score falls into.
    /// </summary>
    /// <param name="score">The contact's current score. May be negative.</param>
    /// <param name="warmThreshold">Score at which a contact becomes Warm.</param>
    /// <param name="hotThreshold">Score at which a contact becomes Hot.</param>
    LeadTier GetTier(int score, int warmThreshold, int hotThreshold);

    /// <summary>
    /// Adds points to a score, and says whether that moved the contact to a new tier.
    /// </summary>
    /// <returns>
    /// The new score, the tier before, and the tier after. Compare the two tiers to
    /// decide whether anything downstream should happen.
    /// </returns>
    LeadScoreChange ApplyPoints(int currentScore, int points, int warmThreshold, int hotThreshold);
}
