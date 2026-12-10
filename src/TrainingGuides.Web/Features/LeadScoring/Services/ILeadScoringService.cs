using CMS.ContactManagement;

namespace TrainingGuides.Web.Features.LeadScoring.Services;

/// <summary>
/// Reads and writes a contact's lead score.
/// </summary>
/// <remarks>
/// Everything that touches the database lives here, and nothing in here can be unit
/// tested in this project — <c>ContactInfo</c> derives from <c>AbstractInfoBase</c>,
/// which cannot be faked. The scoring rules themselves live in
/// <see cref="ILeadScoreCalculator"/>, which can.
/// </remarks>
public interface ILeadScoringService
{
    /// <summary>
    /// Adds points to a contact's score and saves the result.
    /// </summary>
    /// <param name="contact">The contact to score.</param>
    /// <param name="points">Points to add. May be negative.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What changed, so the caller can decide whether anything should follow.</returns>
    Task<LeadScoreChange> AddPoints(ContactInfo contact, int points, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the thresholds that separate Cold, Warm and Hot.
    /// </summary>
    /// <remarks>
    /// Read fresh on every call rather than cached at startup, so that editing a
    /// threshold in the admin UI takes effect without restarting the application.
    /// </remarks>
    LeadScoreThresholds GetThresholds();
}
