using TrainingGuides.Web.Features.LeadScoring.Shared;
using Xunit;

namespace TrainingGuides.Web.Tests.Features.LeadScoring.Shared;

/// <summary>
/// Tests for the gate that keeps bursts out of the shared automation trigger queue.
/// </summary>
/// <remarks>
/// The queue is small, in memory, and shared with the built-in Form trigger. When it
/// fills, Xperience drops whatever arrives next — which can be the form trigger the
/// other scoring rules run on. So a burst of contact saves must not cost one slot each.
/// </remarks>
public class OncePerWindowTests
{
    /// <summary>
    /// A clock the test moves by hand, so the window can pass without the test waiting
    /// for it.
    /// </summary>
    private sealed class StoppedClock(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset now = start;

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan amount) => now += amount;
    }

    private static readonly DateTimeOffset start = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void FirstCallForAKey_IsLetThrough()
    {
        var gate = new OncePerWindow<int>(TimeSpan.FromSeconds(2), new StoppedClock(start));

        Assert.True(gate.TryEnter(1));
    }

    [Fact]
    public void SecondCallWithinTheWindow_IsRefused()
    {
        var clock = new StoppedClock(start);
        var gate = new OncePerWindow<int>(TimeSpan.FromSeconds(2), clock);

        Assert.True(gate.TryEnter(1));

        clock.Advance(TimeSpan.FromMilliseconds(1500));

        Assert.False(gate.TryEnter(1));
    }

    [Fact]
    public void CallAfterTheWindowHasPassed_IsLetThrough()
    {
        var clock = new StoppedClock(start);
        var gate = new OncePerWindow<int>(TimeSpan.FromSeconds(2), clock);

        Assert.True(gate.TryEnter(1));

        clock.Advance(TimeSpan.FromSeconds(2));

        Assert.True(gate.TryEnter(1));
    }

    [Fact]
    public void DifferentKeys_DoNotBlockEachOther()
    {
        var gate = new OncePerWindow<int>(TimeSpan.FromSeconds(2), new StoppedClock(start));

        Assert.True(gate.TryEnter(1));
        Assert.True(gate.TryEnter(2));
        Assert.False(gate.TryEnter(1));
    }

    [Fact]
    public void RepeatedRefusals_DoNotExtendTheWindow()
    {
        var clock = new StoppedClock(start);
        var gate = new OncePerWindow<int>(TimeSpan.FromSeconds(2), clock);

        Assert.True(gate.TryEnter(1));

        clock.Advance(TimeSpan.FromMilliseconds(1000));
        Assert.False(gate.TryEnter(1));

        clock.Advance(TimeSpan.FromMilliseconds(1000));

        // Two seconds after the call that passed, not after the last refusal.
        Assert.True(gate.TryEnter(1));
    }

    [Fact]
    public void StringKeys_WorkForLogMessageGating()
    {
        var gate = new OncePerWindow<string>(TimeSpan.FromHours(1), new StoppedClock(start));

        Assert.True(gate.TryEnter("trigger:no-field"));
        Assert.False(gate.TryEnter("trigger:no-field"));
        Assert.True(gate.TryEnter("trigger:missing-field:Coffee"));
    }
}
