namespace TrainingGuides.Web.Features.LeadScoring.Services;

/// <summary>
/// The scores at which a contact becomes Warm, then Hot.
/// </summary>
/// <param name="Warm">Score at which a contact stops being Cold.</param>
/// <param name="Hot">Score at which a contact becomes Hot.</param>
public readonly record struct LeadScoreThresholds(int Warm, int Hot);
