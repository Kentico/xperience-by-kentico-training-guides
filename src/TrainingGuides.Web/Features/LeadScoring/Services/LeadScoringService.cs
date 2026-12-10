using CMS.ContactManagement;
using CMS.DataEngine;
using CMS.Helpers;
using TrainingGuides.ProjectSettings;
using TrainingGuides.Web.Features.LeadScoring.Shared;

namespace TrainingGuides.Web.Features.LeadScoring.Services;

/// <summary>
/// Reads and writes a contact's lead score.
/// </summary>
public class LeadScoringService(
    ILeadScoreCalculator leadScoreCalculator,
    IInfoProvider<GlobalSettingsKeyInfo> globalSettingsKeyInfoProvider,
    IInfoProvider<ContactInfo> contactInfoProvider,
    IProgressiveCache progressiveCache,
    ILogger<LeadScoringService> logger) : ILeadScoringService
{
    /// <summary>
    /// How long the thresholds are held before being read again. Short, and backed by
    /// a dependency on the settings themselves, so editing a threshold in the admin
    /// takes effect at once rather than at the end of this window.
    /// </summary>
    private const int THRESHOLD_CACHE_MINUTES = 10;

    /// <inheritdoc />
    public LeadScoreThresholds GetThresholds() =>
        progressiveCache.Load(
            cacheSettings =>
            {
                if (cacheSettings.Cached)
                {
                    cacheSettings.CacheDependency = CacheHelper.GetCacheDependency(
                        $"{GlobalSettingsKeyInfo.OBJECT_TYPE}|all");
                }

                return ReadThresholds();
            },
            new CacheSettings(THRESHOLD_CACHE_MINUTES, nameof(LeadScoringService), nameof(GetThresholds)));

    /// <inheritdoc />
    public async Task<LeadScoreChange> AddPoints(ContactInfo contact, int points, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contact);

        var thresholds = GetThresholds();
        int currentScore = ValidationHelper.GetInteger(contact.GetValue(LeadScoringConstants.SCORE_FIELD), 0);

        var change = leadScoreCalculator.ApplyPoints(currentScore, points, thresholds.Warm, thresholds.Hot);

        // Skip the write when nothing moved. This keeps pointless updates off the
        // contact, which also matters for the contact-change trigger: every save of a
        // contact is a chance to start another automation.
        if (change.NewScore == change.PreviousScore && !change.TierChanged)
        {
            return change;
        }

        contact.SetValue(LeadScoringConstants.SCORE_FIELD, change.NewScore);
        contact.SetValue(LeadScoringConstants.TIER_FIELD, change.NewTier.ToString());

        // The provider's async save, rather than wrapping the synchronous one in
        // Task.Run: that would only have looked cancellable, because once the write
        // started nothing could stop it, and it would have held a thread pool thread
        // for the duration.
        await contactInfoProvider.SetAsync(contact, cancellationToken);

        logger.LogInformation(
            "Lead score for contact {ContactID} changed from {PreviousScore} to {NewScore} ({PreviousTier} to {NewTier}).",
            contact.ContactID,
            change.PreviousScore,
            change.NewScore,
            change.PreviousTier,
            change.NewTier);

        return change;
    }

    private LeadScoreThresholds ReadThresholds()
    {
        var settings = globalSettingsKeyInfoProvider.Get()
            .WhereEquals(nameof(GlobalSettingsKeyInfo.GlobalSettingsKeyName), LeadScoringConstants.WARM_THRESHOLD_KEY)
            .Or()
            .WhereEquals(nameof(GlobalSettingsKeyInfo.GlobalSettingsKeyName), LeadScoringConstants.HOT_THRESHOLD_KEY)
            .GetEnumerableTypedResult()
            .ToList();

        return new LeadScoreThresholds(
            Warm: ReadThreshold(settings, LeadScoringConstants.WARM_THRESHOLD_KEY, LeadScoringConstants.DEFAULT_WARM_THRESHOLD),
            Hot: ReadThreshold(settings, LeadScoringConstants.HOT_THRESHOLD_KEY, LeadScoringConstants.DEFAULT_HOT_THRESHOLD));
    }

    private int ReadThreshold(IEnumerable<GlobalSettingsKeyInfo> settings, string keyName, int fallback)
    {
        string? value = settings
            .FirstOrDefault(setting => setting.GlobalSettingsKeyName.Equals(keyName, StringComparison.OrdinalIgnoreCase))
            ?.GlobalSettingsKeyValue;

        if (int.TryParse(value, out int threshold))
        {
            return threshold;
        }

        logger.LogWarning(
            "Lead scoring setting {SettingsKey} is missing or is not a whole number, so {Fallback} was used instead.",
            keyName,
            fallback);

        return fallback;
    }
}
