using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using TrainingGuides.Admin.Automation.CrmSync;

namespace TrainingGuides.Admin.Tests.Automation.CrmSync;

public class SimulatedDynamicsCrmClientTests
{
    private static readonly DynamicsRecord lead = new("lead", "leads", new Dictionary<string, object?>());


    [Fact]
    public async Task Upsert_NoExistingRecords_Creates()
    {
        var outcome = await Client(existingRate: 0).Upsert(Request("jane@example.com"), CancellationToken.None);

        Assert.Equal(CrmSyncResults.CREATED, outcome.Result);
        Assert.NotNull(outcome.RecordId);
    }


    [Fact]
    public async Task Upsert_ExistingRecordAndUpdate_UpdatesTheSameRecordEveryTime()
    {
        var client = Client(existingRate: 100);

        var first = await client.Upsert(Request("jane@example.com"), CancellationToken.None);
        var second = await client.Upsert(Request("JANE@example.com"), CancellationToken.None);

        Assert.Equal(CrmSyncResults.UPDATED, first.Result);
        Assert.Equal(first.RecordId, second.RecordId);
    }


    [Fact]
    public async Task Upsert_ExistingRecordAndSkip_Skips()
    {
        var outcome = await Client(existingRate: 100).Upsert(
            Request("jane@example.com", SyncContactToDynamicsActionProperties.DUPLICATE_SKIP), CancellationToken.None);

        Assert.Equal(CrmSyncResults.SKIPPED, outcome.Result);
        Assert.Contains("emailaddress1", outcome.Reason);
    }


    [Fact]
    public async Task Upsert_FailureRate100_Fails()
    {
        var outcome = await Client(existingRate: 0, failureRate: 100).Upsert(Request("jane@example.com"), CancellationToken.None);

        Assert.Equal(CrmSyncResults.FAILED, outcome.Result);
    }


    [Fact]
    public async Task Upsert_PhoneKey_SameEmailDifferentPhone_KeepsTheRecordId()
    {
        var client = Client(existingRate: 100);

        var withPhone = await client.Upsert(Request("jane@example.com", phone: "+1 (555) 123-4567"), CancellationToken.None);
        var withoutPhone = await client.Upsert(Request("jane@example.com"), CancellationToken.None);

        Assert.Equal(withoutPhone.RecordId, withPhone.RecordId);
    }


    private static CrmSyncRequest Request(
        string email,
        string duplicateHandling = SyncContactToDynamicsActionProperties.DUPLICATE_UPDATE,
        string? phone = null)
    {
        var keys = new List<KeyValuePair<string, string>> { new(DynamicsSchema.EMAIL, email) };

        if (phone is not null)
        {
            keys.Add(new(DynamicsSchema.MOBILE_PHONE, phone));
        }

        return new CrmSyncRequest(lead, keys, duplicateHandling);
    }


    private static SimulatedDynamicsCrmClient Client(int existingRate, int failureRate = 0) => new(
        Options.Create(new CrmSyncAutomationOptions
        {
            Simulation = new CrmSyncSimulationOptions
            {
                LatencyMs = 0,
                ExistingRecordRatePercent = existingRate,
                FailureRatePercent = failureRate,
            },
        }),
        NullLogger<SimulatedDynamicsCrmClient>.Instance);
}
