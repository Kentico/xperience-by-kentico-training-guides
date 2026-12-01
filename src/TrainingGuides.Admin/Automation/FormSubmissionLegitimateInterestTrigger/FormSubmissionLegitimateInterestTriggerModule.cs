using CMS;
using CMS.Activities;
using CMS.Core;
using CMS.DataEngine;
using Microsoft.Extensions.DependencyInjection;
using TrainingGuides.Admin.Automation.FormSubmissionLegitimateInterestTrigger;

[assembly: RegisterModule(typeof(FormSubmissionLegitimateInterestTriggerModule))]

namespace TrainingGuides.Admin.Automation.FormSubmissionLegitimateInterestTrigger;

/// <summary>
/// Connects activity logging to <see cref="FormSubmissionLegitimateInterestTriggerDispatchHandler"/> when the application starts.
/// </summary>
internal sealed class FormSubmissionLegitimateInterestTriggerModule : Module
{


    public FormSubmissionLegitimateInterestTriggerModule()
        : base(nameof(FormSubmissionLegitimateInterestTriggerModule))
    {
    }


    protected override void OnInit(ModuleInitParameters parameters)
    {
        base.OnInit(parameters);

        // One instance for the application's lifetime, because the handler's throttle has to remember earlier dispatches.
        // Its services come from the application's container (parameters.Services), not from a service locator
        // (see https://docs.kentico.com/documentation/developers-and-admins/customization/run-code-on-application-startup)
        var dispatchHandler = ActivatorUtilities.CreateInstance<FormSubmissionLegitimateInterestTriggerDispatchHandler>(parameters.Services);

        // Xperience saves logged activities in batches (every 10 seconds by default), so the bulk insert event
        // is the one that sees every form submission
        ActivityEvents.ActivityBulkInsertPerformed.After += dispatchHandler.Handle;
    }
}
