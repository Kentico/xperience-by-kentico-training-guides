using TrainingGuides.Admin.Automation.CrmSync;

namespace TrainingGuides.Admin.Tests.Automation.CrmSync;

public class CrmSyncAutomationOptionsValidatorTests
{
    [Fact]
    public void Validate_PercentOutOfRange_FailsNamingTheSetting()
    {
        var options = new CrmSyncAutomationOptions
        {
            Simulation = new CrmSyncSimulationOptions { FailureRatePercent = 101 },
        };

        var result = new CrmSyncAutomationOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains("TrainingGuides:CrmSyncAutomation:Simulation:FailureRatePercent", result.FailureMessage);
    }
}
