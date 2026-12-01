using TrainingGuides.Admin.Automation.CrmSync;

namespace TrainingGuides.Admin.Tests.Automation.CrmSync;

public class CrmSyncAutomationOptionsValidatorTests
{
    private readonly CrmSyncAutomationOptionsValidator validator = new();


    [Fact]
    public void Validate_Defaults_Succeeds() =>
        Assert.True(validator.Validate(null, new CrmSyncAutomationOptions()).Succeeded);


    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(0, 101, 0)]
    [InlineData(0, 0, -5)]
    public void Validate_OutOfRangeSimulation_FailsNamingTheSetting(int failureRate, int existingRate, int latency)
    {
        var options = new CrmSyncAutomationOptions
        {
            Simulation = new CrmSyncSimulationOptions
            {
                FailureRatePercent = failureRate,
                ExistingRecordRatePercent = existingRate,
                LatencyMs = latency,
            },
        };

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains("TrainingGuides:CrmSyncAutomation:Simulation", result.FailureMessage);
    }


    [Fact]
    public void Validate_EmptyConsentCodeName_Fails()
    {
        var result = validator.Validate(null, new CrmSyncAutomationOptions { MarketingConsentCodeName = " " });

        Assert.True(result.Failed);
        Assert.Contains("MarketingConsentCodeName", result.FailureMessage);
    }
}
