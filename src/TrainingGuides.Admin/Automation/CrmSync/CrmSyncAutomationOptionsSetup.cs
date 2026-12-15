using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Binds <see cref="CrmSyncAutomationOptions"/> from the <c>TrainingGuides:CrmSyncAutomation</c> section of the application configuration.
/// </summary>
/// <remarks>
/// An <see cref="IConfigureOptions{TOptions}"/> class rather than a <c>Configure</c> call in <c>Program.cs</c>,
/// so the admin project can register it without being handed the configuration object.
/// </remarks>
public class CrmSyncAutomationOptionsSetup(IConfiguration configuration) : IConfigureOptions<CrmSyncAutomationOptions>
{
    public void Configure(CrmSyncAutomationOptions options) =>
        configuration.GetSection(CrmSyncAutomationOptions.SECTION_NAME).Bind(options);
}
