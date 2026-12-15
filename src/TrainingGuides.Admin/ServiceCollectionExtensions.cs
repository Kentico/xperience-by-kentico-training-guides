using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TrainingGuides.Admin.Automation.CrmSync;
using TrainingGuides.Admin.ProductStock;

namespace TrainingGuides.Admin;

public static class ServiceCollectionExtensions
{
    public static void AddTrainingGuidesAdminServices(this IServiceCollection services) =>
        services.AddTransient<IProductMetadataRetriever, ProductMetadataRetriever>()
                .AddTransient<IDefaultContentLanguageRetriever, DefaultContentLanguageRetriever>()
                // The clock as a dependency, so time-dependent code can be tested with a fake TimeProvider
                .AddSingleton(TimeProvider.System)
                .AddCrmSyncAutomation();


    /// <summary>
    /// Registers the services of the Sync to Dynamics 365 automation step. The step, its condition and the consent
    /// installer register themselves through assembly attributes.
    /// </summary>
    private static IServiceCollection AddCrmSyncAutomation(this IServiceCollection services)
    {
        services.ConfigureOptions<CrmSyncAutomationOptionsSetup>();

        // Fails application startup on invalid settings instead of failing the first sync step
        // TryAddEnumerable, because IValidateOptions supports several validators: registering this method twice
        // must not run the same validator twice
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<CrmSyncAutomationOptions>, CrmSyncAutomationOptionsValidator>());
        services.AddOptions<CrmSyncAutomationOptions>().ValidateOnStart();

        // The only place that decides which CRM the step talks to - swap the simulator for a real client here
        services.AddTransient<ICrmClient, SimulatedDynamicsCrmClient>();

        services.AddTransient<CrmSyncActivityLogger>();
        services.AddTransient<CrmSyncSubjectGatherer>();
        services.AddSingleton<IContactFieldCatalog, ContactFieldCatalog>();
        services.AddTransient<CrmLeadSourceOptionsProvider>();
        services.AddTransient<CrmRatingOptionsProvider>();
        services.AddTransient<DynamicsOwningTeamOptionsProvider>();
        services.AddTransient<ContactFieldSelectorDataProvider>();

        return services;
    }
}
