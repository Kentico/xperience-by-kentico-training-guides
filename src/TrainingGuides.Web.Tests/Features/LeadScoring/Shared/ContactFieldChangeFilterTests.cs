using TrainingGuides.Web.Features.LeadScoring.Shared;
using Xunit;

namespace TrainingGuides.Web.Tests.Features.LeadScoring.Shared;

/// <summary>
/// Tests for the loop guard on the contact field trigger.
/// </summary>
/// <remarks>
/// The failure this protects against is not a wrong answer on a screen. It is the
/// application scoring one contact for ever: the automation writes the score, the
/// write fires the trigger, the trigger starts the automation. Nothing else in the
/// feature stops that, so it is worth a handful of tests.
/// </remarks>
public class ContactFieldChangeFilterTests
{
    [Fact]
    public void RemoveOwnWrites_ScoreAndTierOnly_ReportsNothing()
    {
        string[] changed = [
            LeadScoringConstants.SCORE_FIELD,
            LeadScoringConstants.TIER_FIELD];

        Assert.Empty(ContactFieldChangeFilter.RemoveOwnWrites(changed));
    }

    [Fact]
    public void RemoveOwnWrites_ScoreFieldAlone_ReportsNothing()
    {
        string[] changed = [LeadScoringConstants.SCORE_FIELD];

        Assert.Empty(ContactFieldChangeFilter.RemoveOwnWrites(changed));
    }

    [Fact]
    public void RemoveOwnWrites_DifferentCasing_StillReportsNothing()
    {
        // The database does not care about casing and neither does the admin UI, so a
        // guard that only matched the exact spelling would let the loop through.
        string[] changed = [
            LeadScoringConstants.SCORE_FIELD.ToUpperInvariant(),
            LeadScoringConstants.TIER_FIELD.ToLowerInvariant()];

        Assert.Empty(ContactFieldChangeFilter.RemoveOwnWrites(changed));
    }

    [Fact]
    public void RemoveOwnWrites_SomebodyElsesField_ReportsIt()
    {
        string[] changed = ["TrainingGuidesContactFavoriteCoffee"];

        Assert.Equal(["TrainingGuidesContactFavoriteCoffee"], ContactFieldChangeFilter.RemoveOwnWrites(changed));
    }

    [Fact]
    public void RemoveOwnWrites_OurFieldsMixedWithAnother_ReportsOnlyTheOther()
    {
        // The case that matters most. A marketer editing the coffee field on a contact
        // whose score is also being corrected must still start the process.
        string[] changed = [
            LeadScoringConstants.SCORE_FIELD,
            "TrainingGuidesContactFavoriteCoffee",
            LeadScoringConstants.TIER_FIELD];

        Assert.Equal(["TrainingGuidesContactFavoriteCoffee"], ContactFieldChangeFilter.RemoveOwnWrites(changed));
    }

    [Fact]
    public void RemoveOwnWrites_NothingChanged_ReportsNothing() =>
        Assert.Empty(ContactFieldChangeFilter.RemoveOwnWrites([]));

    [Fact]
    public void RemoveOwnWrites_Null_ReportsNothing() =>
        Assert.Empty(ContactFieldChangeFilter.RemoveOwnWrites(null));

    [Fact]
    public void RemoveOwnWrites_BlankEntries_AreDropped()
    {
        string[] changed = ["", "   ", "ContactEmail"];

        Assert.Equal(["ContactEmail"], ContactFieldChangeFilter.RemoveOwnWrites(changed));
    }
}
