using CMS.Automation;
using Kentico.Xperience.Admin.Base;
using TrainingGuides.Web.Features.LeadScoring.Automation;

[assembly: RegisterAutomationCondition<TierChangedCondition>(
    identifier: TierChangedCondition.IDENTIFIER,
    displayName: "Lead tier changed",
    Description = "Follows the true branch only on the run where the contact moved to a different lead tier.",
    IconName = Icons.ArrowUpLine)]

namespace TrainingGuides.Web.Features.LeadScoring.Automation;

/// <summary>
/// Automation step that branches on whether this run moved the contact to a new tier.
/// </summary>
/// <remarks>
/// <para>
/// This exists instead of a plain "is the score above 80" check, which would be true
/// on every scoring event once a contact passed the threshold. A contact browsing five
/// pages would notify sales five times. Reading the note left by the scoring step means
/// the notification fires on the run where the crossing happened, and not again.
/// </para>
/// <para>
/// Read-only by design, as conditions should be. Xperience may evaluate a condition
/// more than once, so a condition that wrote anything could write it twice. The false
/// branch is also the safe default: a condition that throws or times out follows it,
/// and here that means "nothing to announce".
/// </para>
/// </remarks>
public class TierChangedCondition(ILogger<TierChangedCondition> logger)
    : AutomationCondition<TierChangedConditionProperties>
{
    /// <summary>
    /// Identifier stored with every process that uses this step, so it must never
    /// change. Renaming it breaks live processes, and a marketer cannot repair them
    /// in Automation Builder. Ship a new class with a new identifier instead.
    /// </summary>
    public const string IDENTIFIER = "TrainingGuides.LeadTierChanged";

    public override async Task<bool> Evaluate(
        TierChangedConditionProperties properties,
        AutomationProcessContext context,
        CancellationToken cancellationToken)
    {
        var scoring = await context.GetProcessData<LeadScoringProcessData>(cancellationToken);

        if (scoring is null || scoring.Changes.Count == 0)
        {
            // Either no scoring step has run before this one in this process, or one
            // ran and failed. An action that throws does not stop the process, so the
            // contact arrives here with nothing recorded.
            logger.LogWarning(
                "The {Step} step found no lead scoring data for this process, so it follows the false branch. "
                + "Either no Adjust lead score step runs before it, or one ran and failed.",
                IDENTIFIER);

            return false;
        }

        bool wholeProcess = properties.Scope == TierChangedConditionProperties.SCOPE_WHOLE_PROCESS;

        bool changed = wholeProcess
            ? scoring.TierChangedInProcess()
            : scoring.TierChangedInLastStep();

        if (!changed)
        {
            return false;
        }

        if (!properties.OnlyWhenImproved)
        {
            return true;
        }

        return scoring.TierAfter() > scoring.TierBefore(wholeProcess);
    }
}
