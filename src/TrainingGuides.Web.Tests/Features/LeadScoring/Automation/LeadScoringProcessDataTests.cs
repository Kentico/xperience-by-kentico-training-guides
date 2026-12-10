using TrainingGuides.Web.Features.LeadScoring.Automation;
using TrainingGuides.Web.Features.LeadScoring.Shared;
using Xunit;

namespace TrainingGuides.Web.Tests.Features.LeadScoring.Automation;

/// <summary>
/// Tests for the record a process keeps of its scoring steps.
/// </summary>
/// <remarks>
/// The case worth protecting is two scoring steps before one check. Every step in a
/// process shares one slot per process data type, so a step that replaced the record
/// instead of adding to it would throw away an earlier tier crossing, and the activity
/// that should announce it would never be logged. Nothing visible would go wrong: the
/// score would still be right.
/// </remarks>
public class LeadScoringProcessDataTests
{
    private static LeadScoreStepResult Step(
        int previousScore, int newScore, LeadTier previousTier, LeadTier newTier) =>
        new()
        {
            PreviousScore = previousScore,
            NewScore = newScore,
            PreviousTier = previousTier,
            NewTier = newTier
        };

    [Fact]
    public void NoStepsYet_ReportsNoChange()
    {
        var data = new LeadScoringProcessData();

        Assert.Null(data.GetLatestChange());
        Assert.False(data.TierChangedInLastStep());
        Assert.False(data.TierChangedInProcess());
        Assert.Null(data.TierBefore(wholeProcess: true));
        Assert.Null(data.TierAfter());
    }

    [Fact]
    public void OneStepThatCrosses_ReportsAChangeEitherWay()
    {
        var data = new LeadScoringProcessData
        {
            Changes = [Step(20, 30, LeadTier.Cold, LeadTier.Warm)]
        };

        Assert.True(data.TierChangedInLastStep());
        Assert.True(data.TierChangedInProcess());
        Assert.Equal(LeadTier.Cold, data.TierBefore(wholeProcess: true));
        Assert.Equal(LeadTier.Warm, data.TierAfter());
    }

    [Fact]
    public void OneStepThatDoesNotCross_ReportsNoChange()
    {
        var data = new LeadScoringProcessData
        {
            Changes = [Step(30, 45, LeadTier.Warm, LeadTier.Warm)]
        };

        Assert.False(data.TierChangedInLastStep());
        Assert.False(data.TierChangedInProcess());
    }

    /// <summary>
    /// The regression test. A marketer builds "+10 for the form, +5 if they ticked the
    /// box" and puts one check after both. The crossing happened in the first step.
    /// </summary>
    [Fact]
    public void FirstStepCrossesAndSecondDoesNot_WholeProcessStillSeesTheCrossing()
    {
        var data = new LeadScoringProcessData
        {
            Changes =
            [
                Step(20, 30, LeadTier.Cold, LeadTier.Warm),
                Step(30, 35, LeadTier.Warm, LeadTier.Warm)
            ]
        };

        // Looking only at the step before the check misses it, which is why the step
        // offers a choice rather than guessing.
        Assert.False(data.TierChangedInLastStep());

        Assert.True(data.TierChangedInProcess());
        Assert.Equal(LeadTier.Cold, data.TierBefore(wholeProcess: true));
        Assert.Equal(LeadTier.Warm, data.TierAfter());
    }

    [Fact]
    public void StepsThatCrossAndCrossBack_ReportNoChangeOverTheProcess()
    {
        var data = new LeadScoringProcessData
        {
            Changes =
            [
                Step(20, 30, LeadTier.Cold, LeadTier.Warm),
                Step(30, 10, LeadTier.Warm, LeadTier.Cold)
            ]
        };

        // The last step did move the contact, so a check placed after it reacts.
        Assert.True(data.TierChangedInLastStep());

        // Across the whole process the contact ended where it started.
        Assert.False(data.TierChangedInProcess());
    }

    [Fact]
    public void TierBefore_LastStepScope_UsesTheMostRecentStep()
    {
        var data = new LeadScoringProcessData
        {
            Changes =
            [
                Step(20, 30, LeadTier.Cold, LeadTier.Warm),
                Step(30, 90, LeadTier.Warm, LeadTier.Hot)
            ]
        };

        Assert.Equal(LeadTier.Warm, data.TierBefore(wholeProcess: false));
        Assert.Equal(LeadTier.Cold, data.TierBefore(wholeProcess: true));
        Assert.Equal(LeadTier.Hot, data.TierAfter());
    }
}
