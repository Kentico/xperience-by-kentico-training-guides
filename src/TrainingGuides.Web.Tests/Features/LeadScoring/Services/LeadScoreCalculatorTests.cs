using TrainingGuides.Web.Features.LeadScoring.Services;
using TrainingGuides.Web.Features.LeadScoring.Shared;
using Xunit;

namespace TrainingGuides.Web.Tests.Features.LeadScoring.Services;

/// <summary>
/// Tests for the scoring rules.
/// </summary>
/// <remarks>
/// There are no mocks here, and that is the point. The calculator takes integers and
/// returns an enum, so every rule can be checked directly. The service that reads and
/// writes the contact has no tests, because ContactInfo cannot be faked in this
/// project — see MemberContactServiceTests, commented out for that reason.
/// </remarks>
public class LeadScoreCalculatorTests
{
    private const int WARM = 30;
    private const int HOT = 80;

    private readonly LeadScoreCalculator calculator = new();

    [Theory]
    [InlineData(0, LeadTier.Cold)]
    [InlineData(29, LeadTier.Cold)]
    [InlineData(30, LeadTier.Warm)]
    [InlineData(31, LeadTier.Warm)]
    [InlineData(79, LeadTier.Warm)]
    [InlineData(80, LeadTier.Hot)]
    [InlineData(81, LeadTier.Hot)]
    [InlineData(10000, LeadTier.Hot)]
    public void GetTier_ReturnsExpectedTier(int score, LeadTier expected) =>
        Assert.Equal(expected, calculator.GetTier(score, WARM, HOT));

    [Fact]
    public void GetTier_TreatsAThresholdAsInclusive()
    {
        Assert.Equal(LeadTier.Warm, calculator.GetTier(WARM, WARM, HOT));
        Assert.Equal(LeadTier.Hot, calculator.GetTier(HOT, WARM, HOT));
    }

    [Fact]
    public void GetTier_ReturnsColdForANegativeScore() =>
        Assert.Equal(LeadTier.Cold, calculator.GetTier(-50, WARM, HOT));

    [Fact]
    public void GetTier_DoesNotInvertWhenThresholdsAreTheWrongWayRound()
    {
        // Someone types the thresholds into the admin UI backwards. The tiers should
        // still read low to high rather than silently reversing.
        Assert.Equal(LeadTier.Cold, calculator.GetTier(10, hotThreshold: WARM, warmThreshold: HOT));
        Assert.Equal(LeadTier.Warm, calculator.GetTier(50, hotThreshold: WARM, warmThreshold: HOT));
        Assert.Equal(LeadTier.Hot, calculator.GetTier(90, hotThreshold: WARM, warmThreshold: HOT));
    }

    [Fact]
    public void GetTier_HandlesEqualThresholds()
    {
        // Warm has no room to exist, so a contact is either Cold or Hot.
        Assert.Equal(LeadTier.Cold, calculator.GetTier(49, 50, 50));
        Assert.Equal(LeadTier.Hot, calculator.GetTier(50, 50, 50));
    }

    [Fact]
    public void ApplyPoints_AddsToTheScore()
    {
        var change = calculator.ApplyPoints(currentScore: 10, points: 20, WARM, HOT);

        Assert.Equal(10, change.PreviousScore);
        Assert.Equal(30, change.NewScore);
    }

    [Fact]
    public void ApplyPoints_ReportsACrossingIntoANewTier()
    {
        var change = calculator.ApplyPoints(currentScore: 75, points: 20, WARM, HOT);

        Assert.True(change.TierChanged);
        Assert.True(change.TierImproved);
        Assert.Equal(LeadTier.Warm, change.PreviousTier);
        Assert.Equal(LeadTier.Hot, change.NewTier);
    }

    [Fact]
    public void ApplyPoints_ReportsNoChangeWhenTheContactWasAlreadyInThatTier()
    {
        // This is the case that would spam sales with one notification per page view
        // if the automation branched on "score is above the threshold" instead.
        var change = calculator.ApplyPoints(currentScore: 90, points: 20, WARM, HOT);

        Assert.False(change.TierChanged);
        Assert.Equal(LeadTier.Hot, change.PreviousTier);
        Assert.Equal(LeadTier.Hot, change.NewTier);
    }

    [Fact]
    public void ApplyPoints_ReportsAMoveBackDown()
    {
        var change = calculator.ApplyPoints(currentScore: 85, points: -40, WARM, HOT);

        Assert.True(change.TierChanged);
        Assert.False(change.TierImproved);
        Assert.Equal(LeadTier.Hot, change.PreviousTier);
        Assert.Equal(LeadTier.Warm, change.NewTier);
    }

    [Fact]
    public void ApplyPoints_HandlesZeroPoints()
    {
        var change = calculator.ApplyPoints(currentScore: 40, points: 0, WARM, HOT);

        Assert.False(change.TierChanged);
        Assert.Equal(40, change.NewScore);
    }
}
