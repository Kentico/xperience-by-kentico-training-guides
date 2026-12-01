using Microsoft.Extensions.DependencyInjection;
using TrainingGuides.Admin.Automation.CrmSync;
using TrainingGuides.Admin.ProductStock;

namespace TrainingGuides.Admin;

public static class ServiceCollectionExtensions
{
    public static void AddTrainingGuidesAdminServices(this IServiceCollection services) =>
        services.AddTransient<IProductMetadataRetriever, ProductMetadataRetriever>()
                .AddTransient<IDefaultContentLanguageRetriever, DefaultContentLanguageRetriever>()
                .AddCrmSyncAutomation();


    /// <summary>
    /// Registers the services of the Sync to Dynamics 365 automation step. The step, its condition and the consent
    /// installer register themselves through assembly attributes.
    /// </summary>
    private static IServiceCollection AddCrmSyncAutomation(this IServiceCollection services) =>
        services.ConfigureOptions<CrmSyncAutomationOptionsSetup>()
                // The only place that decides which CRM the step talks to - swap the simulator for a real client here
                .AddTransient<ICrmClient, SimulatedDynamicsCrmClient>()
                .AddTransient<CrmSyncActivityLogger>()
                .AddTransient<CrmSyncSubjectGatherer>()
                .AddSingleton<IContactFieldCatalog, ContactFieldCatalog>()
                .AddTransient<DynamicsOwningTeamOptionsProvider>()
                .AddTransient<ContactFieldSelectorDataProvider>();
}
