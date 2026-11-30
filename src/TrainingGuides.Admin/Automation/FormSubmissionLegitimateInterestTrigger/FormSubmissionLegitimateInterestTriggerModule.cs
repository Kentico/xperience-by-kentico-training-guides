using CMS;
using CMS.Activities;
using CMS.Core;
using CMS.DataEngine;
using TrainingGuides.Admin.Automation.FormSubmissionLegitimateInterestTrigger;

[assembly: RegisterModule(typeof(FormSubmissionLegitimateInterestTriggerModule))]

namespace TrainingGuides.Admin.Automation.FormSubmissionLegitimateInterestTrigger;

/// <summary>
/// Connects activity logging to <see cref="FormSubmissionLegitimateInterestTriggerDispatchHandler"/> when the application starts.
/// </summary>
internal sealed class FormSubmissionLegitimateInterestTriggerModule : Module
{
    // A single shared instance, because the handler's throttle has to remember earlier dispatches
    private static readonly FormSubmissionLegitimateInterestTriggerDispatchHandler dispatchHandler = new();


    public FormSubmissionLegitimateInterestTriggerModule()
        : base(nameof(FormSubmissionLegitimateInterestTriggerModule))
    {
    }


    protected override void OnInit(ModuleInitParameters parameters)
    {
        base.OnInit(parameters);

        // Xperience saves logged activities in batches (every 10 seconds by default), so the bulk insert event
        // is the one that sees every form submission
        ActivityEvents.ActivityBulkInsertPerformed.After += dispatchHandler.Handle;
    }
}
