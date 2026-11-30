using System.Collections.Concurrent;

namespace TrainingGuides.Admin.Automation.FormSubmissionLegitimateInterestTrigger;

/// <summary>
/// Limits how often an automation trigger is fired for the same key, for example the same contact and form.
/// </summary>
/// <remarks>
/// The automation trigger queue has a limited size and is shared by all triggers, so bursts of events
/// (imports, crawlers, retries) must not fill it up. The throttle keeps its state in memory, so it applies
/// per application instance and is reset when the application restarts.
/// </remarks>
/// <typeparam name="TKey">Type identifying what is being throttled.</typeparam>
internal sealed class TriggerDispatchThrottle<TKey>(TimeSpan window)
    where TKey : notnull
{
    // Old entries are only cleaned up above this size, so small sites never pay for the cleanup
    private const int PRUNE_THRESHOLD = 1000;

    private readonly ConcurrentDictionary<TKey, DateTime> lastDispatches = new();


    /// <summary>
    /// Returns <c>true</c> when nothing was fired for <paramref name="key"/> within the throttling window.
    /// </summary>
    public bool TryEnter(TKey key)
    {
        var now = DateTime.UtcNow;

        if (lastDispatches.TryGetValue(key, out var lastDispatch) && now - lastDispatch < window)
        {
            return false;
        }

        lastDispatches[key] = now;

        Prune(now);

        return true;
    }


    private void Prune(DateTime now)
    {
        if (lastDispatches.Count < PRUNE_THRESHOLD)
        {
            return;
        }

        foreach (var entry in lastDispatches)
        {
            if (now - entry.Value >= window)
            {
                lastDispatches.TryRemove(entry.Key, out _);
            }
        }
    }
}
