namespace TrainingGuides.Web.Features.LeadScoring.Shared;

/// <summary>
/// Names of the things lead scoring reads and writes.
/// </summary>
/// <remarks>
/// These strings must match objects that live outside the code: two contact fields
/// on OM.Contact, two global settings keys, and one custom activity type. All of
/// them ship as continuous integration data under App_Data/CIRepository.
/// </remarks>
public static class LeadScoringConstants
{
    /// <summary>
    /// Integer field on the contact holding the current score.
    /// </summary>
    public const string SCORE_FIELD = "TrainingGuidesContactLeadScore";

    /// <summary>
    /// Text field on the contact holding the current <see cref="LeadTier"/> name.
    /// </summary>
    public const string TIER_FIELD = "TrainingGuidesContactLeadScoreTier";

    /// <summary>
    /// Global settings key holding the score at which a contact becomes Warm.
    /// </summary>
    public const string WARM_THRESHOLD_KEY = "LeadScoreWarmThreshold";

    /// <summary>
    /// Global settings key holding the score at which a contact becomes Hot.
    /// </summary>
    public const string HOT_THRESHOLD_KEY = "LeadScoreHotThreshold";

    /// <summary>
    /// Custom activity logged when a contact moves between tiers.
    /// </summary>
    public const string TIER_CHANGED_ACTIVITY = "leadscoretierchanged";

    /// <summary>
    /// Used when a threshold setting is missing or does not parse.
    /// </summary>
    public const int DEFAULT_WARM_THRESHOLD = 30;

    /// <summary>
    /// Used when a threshold setting is missing or does not parse.
    /// </summary>
    public const int DEFAULT_HOT_THRESHOLD = 80;

    /// <summary>
    /// Where the contact update handlers leave the list of changed fields for each other.
    /// </summary>
    /// <remarks>
    /// Every handler watching an event shares one state store, so this name has to be
    /// specific enough not to collide with another feature's.
    /// </remarks>
    public const string CHANGED_FIELDS_STATE_KEY = "TrainingGuides.LeadScoring.ChangedContactFields";

    /// <summary>
    /// Contact fields that lead scoring writes to itself.
    /// </summary>
    /// <remarks>
    /// Changes to these are ignored when deciding whether to fire the contact field
    /// trigger. Without that, scoring a contact would start the automation that scores
    /// the contact.
    /// </remarks>
    public static readonly IReadOnlySet<string> AUTOMATION_WRITTEN_FIELDS =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            SCORE_FIELD,
            TIER_FIELD
        };
}
