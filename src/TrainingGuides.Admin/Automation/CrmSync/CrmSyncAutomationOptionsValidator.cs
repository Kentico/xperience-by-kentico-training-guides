using Microsoft.Extensions.Options;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Checks <see cref="CrmSyncAutomationOptions"/> when the application starts, so a typo in appsettings.json stops the
/// application with a clear message instead of making every sync step misbehave later.
/// </summary>
/// <remarks>
/// An <see cref="IValidateOptions{TOptions}"/> class rather than data annotation attributes, so the project needs no
/// extra package and the rules can be unit tested directly.
/// </remarks>
public class CrmSyncAutomationOptionsValidator : IValidateOptions<CrmSyncAutomationOptions>
{
    private const string SIMULATION_SECTION = CrmSyncAutomationOptions.SECTION_NAME + ":Simulation";


    public ValidateOptionsResult Validate(string? name, CrmSyncAutomationOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.MarketingConsentCodeName))
        {
            failures.Add($"{CrmSyncAutomationOptions.SECTION_NAME}:{nameof(options.MarketingConsentCodeName)} must not be empty.");
        }

        var simulation = options.Simulation;

        if (simulation.LatencyMs < 0)
        {
            failures.Add($"{SIMULATION_SECTION}:{nameof(simulation.LatencyMs)} must be 0 or more.");
        }

        if (!IsPercent(simulation.ExistingRecordRatePercent))
        {
            failures.Add($"{SIMULATION_SECTION}:{nameof(simulation.ExistingRecordRatePercent)} must be between 0 and 100.");
        }

        if (!IsPercent(simulation.FailureRatePercent))
        {
            failures.Add($"{SIMULATION_SECTION}:{nameof(simulation.FailureRatePercent)} must be between 0 and 100.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }


    private static bool IsPercent(int value) => value is >= 0 and <= 100;
}
