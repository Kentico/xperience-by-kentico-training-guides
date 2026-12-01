using TrainingGuides.Admin.Automation.FormSubmissionLegitimateInterestTrigger;

namespace TrainingGuides.Admin.Tests.Automation.FormSubmissionLegitimateInterestTrigger;

public class TriggerDispatchThrottleTests
{
    private static readonly TimeSpan window = TimeSpan.FromSeconds(10);


    [Fact]
    public void TryEnter_SameKeyInsideWindow_IsRejectedUntilTheWindowPasses()
    {
        var clock = new ManualClock();
        var throttle = new TriggerDispatchThrottle<string>(window, clock);

        Assert.True(throttle.TryEnter("contact-1|form-1"));

        clock.Advance(TimeSpan.FromSeconds(9));
        Assert.False(throttle.TryEnter("contact-1|form-1"));

        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(throttle.TryEnter("contact-1|form-1"));
    }


    [Fact]
    public void TryEnter_ConcurrentCallsForSameKey_LetExactlyOneThrough()
    {
        var throttle = new TriggerDispatchThrottle<string>(window, new ManualClock());
        int entered = 0;

        Parallel.For(0, 10_000, _ =>
        {
            if (throttle.TryEnter("contact-1|form-1"))
            {
                Interlocked.Increment(ref entered);
            }
        });

        Assert.Equal(1, entered);
    }


    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset now = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan by) => now += by;
    }
}
