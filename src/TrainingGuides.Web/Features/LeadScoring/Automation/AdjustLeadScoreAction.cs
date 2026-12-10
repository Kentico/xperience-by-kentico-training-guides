using CMS.Automation;
using CMS.ContactManagement;
using Kentico.Xperience.Admin.Base;
using TrainingGuides.Web.Features.LeadScoring.Automation;
using TrainingGuides.Web.Features.LeadScoring.Services;

[assembly: RegisterAutomationAction<AdjustLeadScoreAction>(
    identifier: AdjustLeadScoreAction.IDENTIFIER,
    displayName: "Adjust lead score",
    Description = "Adds points to the contact's lead score and works out their new tier.",
    IconName = Icons.Adjust)]

namespace TrainingGuides.Web.Features.LeadScoring.Automation;

/// <summary>
/// Automation step that adds points to the processed contact's lead score.
/// </summary>
/// <remarks>
/// The step does the arithmetic and saves the contact, then leaves a note for later
/// steps saying whether the contact changed tier. It deliberately does not decide
/// what should happen next — that belongs to the condition step and whatever the
/// marketer puts after it.
/// </remarks>
public class AdjustLeadScoreAction(
    ILeadScoringService leadScoringService,
    ILogger<AdjustLeadScoreAction> logger)
    : AutomationAction<AdjustLeadScoreProperties>
{
    /// <summary>
    /// Identifier stored with every process that uses this step, so it must never
    /// change. Renaming it breaks live processes, and a marketer cannot repair them
    /// in Automation Builder. Ship a new class with a new identifier instead.
    /// </summary>
    public const string IDENTIFIER = "TrainingGuides.AdjustLeadScore";

    public override async Task Execute(
        AdjustLeadScoreProperties properties,
        AutomationProcessContext context,
        CancellationToken cancellationToken)
    {
        ContactInfo contact = await context.GetProcessedObject(cancellationToken);

        var change = await leadScoringService.AddPoints(contact, properties.Points, cancellationToken);

        // Append rather than replace. Every step in a process shares one slot per
        // process data type, so writing a fresh object here would throw away what an
        // earlier scoring step recorded — including a tier crossing that no condition
        // has reacted to yet.
        var scoring = await context.GetProcessData<LeadScoringProcessData>(cancellationToken)
            ?? new LeadScoringProcessData();

        scoring.Changes.Add(new LeadScoreStepResult
        {
            PreviousScore = change.PreviousScore,
            NewScore = change.NewScore,
            PreviousTier = change.PreviousTier,
            NewTier = change.NewTier
        });

        await context.SetProcessData(scoring, cancellationToken);

        if (scoring.Changes.Count > 1)
        {
            logger.LogInformation(
                "Contact {ContactID} has now been scored {StepCount} times in this process. "
                + "A Lead tier changed step set to the whole process will see every crossing; "
                + "one set to the previous step only will see this one.",
                contact.ContactID,
                scoring.Changes.Count);
        }
    }
}
