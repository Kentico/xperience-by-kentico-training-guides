using System.Collections.Concurrent;

namespace TrainingGuides.Web.Features.LeadScoring.Shared;

/// <summary>
/// Lets something happen at most once per key in a given stretch of time.
/// </summary>
/// <remarks>
/// <para>
/// Used for two things here. Firing the contact field trigger: the automation trigger
/// queue is small, held in memory, and shared with the built-in Form trigger, so a
/// burst of contact saves must not fill it — when it fills, Xperience drops triggers,
/// including the Form triggers the other scoring rules depend on.
/// </para>
/// <para>
/// And warning about a misconfigured step: a trigger is evaluated once per firing per
/// process, so a warning without a gate like this becomes thousands of identical lines.
/// </para>
/// <para>
/// State is held in memory, so it applies per application instance and resets on
/// restart. That is the right trade for both uses: the worst case is one extra
/// dispatch or one extra log line.
/// </para>
/// </remarks>
/// <typeparam name="TKey">What is being limited — a contact ID, a message key.</typeparam>
/// <param name="window">How long after one pass the same key is refused.</param>
/// <param name="timeProvider">The clock. Injected so tests move time instead of waiting.</param>
public sealed class OncePerWindow<TKey>(TimeSpan window, TimeProvider timeProvider)
    where TKey : notnull
{
    /// <summary>
    /// Entries are only tidied once the dictionary grows past this, so small sites
    /// never pay for the cleanup.
    /// </summary>
    private const int PRUNE_THRESHOLD = 1000;

    private readonly ConcurrentDictionary<TKey, DateTimeOffset> lastPassed = new();

    /// <summary>
    /// Returns true when nothing has passed for this key within the window.
    /// </summary>
    /// <remarks>
    /// Safe under concurrency: of several simultaneous calls for one key, exactly one
    /// returns true. Reading and then writing as two steps would let two callers both
    /// pass, which for the trigger would mean two dispatches for one change.
    /// </remarks>
    public bool TryEnter(TKey key)
    {
        var now = timeProvider.GetUtcNow();

        while (true)
        {
            if (lastPassed.TryGetValue(key, out var previous))
            {
                if (now - previous < window)
                {
                    return false;
                }

                if (lastPassed.TryUpdate(key, now, previous))
                {
                    break;
                }
            }
            else if (lastPassed.TryAdd(key, now))
            {
                break;
            }
        }

        Prune(now);

        return true;
    }

    private void Prune(DateTimeOffset now)
    {
        if (lastPassed.Count < PRUNE_THRESHOLD)
        {
            return;
        }

        foreach (var entry in lastPassed)
        {
            if (now - entry.Value >= window)
            {
                lastPassed.TryRemove(entry.Key, out _);
            }
        }
    }
}
