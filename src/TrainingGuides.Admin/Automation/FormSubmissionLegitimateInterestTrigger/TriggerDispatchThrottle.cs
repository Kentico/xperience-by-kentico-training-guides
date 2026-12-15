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
/// <param name="window">How long after a dispatch the same key is rejected.</param>
/// <param name="timeProvider">The clock. Injected so tests can move time forward instead of waiting.</param>
internal sealed class TriggerDispatchThrottle<TKey>(TimeSpan window, TimeProvider timeProvider)
    where TKey : notnull
{
    // Old entries are only cleaned up above this size, so small sites never pay for the cleanup
    private const int PRUNE_THRESHOLD = 1000;

    private readonly ConcurrentDictionary<TKey, DateTime> lastDispatches = new();


    /// <summary>
    /// Returns <c>true</c> when nothing was fired for <paramref name="key"/> within the throttling window.
    /// </summary>
    /// <remarks>
    /// Safe to call from several threads at once: of concurrent calls for the same key, exactly one returns <c>true</c>.
    /// A separate read and write (<c>TryGetValue</c>, then the indexer) would let two threads both pass the check.
    /// </remarks>
    public bool TryEnter(TKey key)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        // Compare-and-swap loop: TryAdd and TryUpdate only succeed if no other thread changed the entry in between
        while (true)
        {
            if (lastDispatches.TryGetValue(key, out var lastDispatch))
            {
                if (now - lastDispatch < window)
                {
                    return false;
                }

                if (lastDispatches.TryUpdate(key, now, lastDispatch))
                {
                    break;
                }
            }
            else if (lastDispatches.TryAdd(key, now))
            {
                break;
            }
        }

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
