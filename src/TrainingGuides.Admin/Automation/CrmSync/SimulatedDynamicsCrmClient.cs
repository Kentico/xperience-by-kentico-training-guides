using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Stands in for Dynamics 365. Nothing leaves the application.
/// </summary>
/// <remarks>
/// This is a sample project, so the integration is simulated on purpose - but the behaviour a marketer sees
/// is the behaviour a real connector would produce: duplicate detection decides between a create and an
/// update, the record identifier is stable so a second sync of the same person lands on the same record,
/// and the call can fail.
/// <para>
/// Whether a matching record exists is derived from a hash of each match value, so one contact always gets
/// the same answer and a demo is repeatable. Failure is the exception: it is genuinely random, because a
/// retry that can never succeed makes a poor demonstration of a retry branch.
/// </para>
/// </remarks>
public class SimulatedDynamicsCrmClient(
    IOptions<CrmSyncAutomationOptions> options,
    ILogger<SimulatedDynamicsCrmClient> logger) : ICrmClient
{
    public async Task<CrmSyncOutcome> Upsert(CrmSyncRequest request, CancellationToken cancellationToken)
    {
        var settings = options.Value.Simulation;

        if (settings.LatencyMs > 0)
        {
            await Task.Delay(settings.LatencyMs, cancellationToken);
        }

        if (Roll() < settings.FailureRatePercent)
        {
            // Shaped like the Dataverse Web API's own error payload, so the failure branch of a process is
            // demonstrated against something recognisable. Thrown, not returned, because that is what a real
            // client does with a throttled (HTTP 429) response - see CrmClientException.
            throw new CrmClientException(
                "0x80072322 Service Protection API limit exceeded: too many requests in the sliding window.");
        }

        bool exists = request.MatchKeys.Any(key => Stable(key.Value) % 100 < settings.ExistingRecordRatePercent);

        if (!exists)
        {
            return Created(request, DeterministicId(request));
        }

        return request.DuplicateHandling switch
        {
            SyncContactToDynamicsActionProperties.DUPLICATE_SKIP => Skipped(request),
            SyncContactToDynamicsActionProperties.DUPLICATE_CREATE => Created(request, Guid.NewGuid()),
            _ => Updated(request, DeterministicId(request)),
        };
    }

    private CrmSyncOutcome Created(CrmSyncRequest request, Guid id)
    {
        Log(request, "created", id);
        return new CrmSyncOutcome(CrmSyncResults.CREATED, id.ToString(), null);
    }

    private CrmSyncOutcome Updated(CrmSyncRequest request, Guid id)
    {
        Log(request, "updated", id);
        return new CrmSyncOutcome(CrmSyncResults.UPDATED, id.ToString(), null);
    }

    private static CrmSyncOutcome Skipped(CrmSyncRequest request) =>
        CrmSyncOutcome.Skipped(
            $"A {request.Record.EntityLogicalName} matching on {string.Join(" or ", request.MatchKeys.Select(key => key.Attribute))} already exists and " +
            "the step is configured to leave existing records alone.");

    private void Log(CrmSyncRequest request, string verb, Guid id) =>
        logger.LogInformation(
            "Simulated Dynamics 365 {Verb} {EntitySet}({RecordId}) with {AttributeCount} attributes at {Organization}.",
            verb,
            request.Record.EntitySetName,
            id,
            request.Record.Attributes.Count,
            string.IsNullOrWhiteSpace(options.Value.OrganizationUrl) ? "(no organization URL configured)" : options.Value.OrganizationUrl);

    private static int Roll() => Random.Shared.Next(100);

    /// <summary>
    /// The identifier the pretend CRM hands back for a given person and table. Deterministic so that a
    /// contact re-synced next week updates the record it created last week, which is what makes
    /// <c>TrainingGuidesContactCrmRecordId</c> worth storing. Derived from the first match key (the e-mail address), so adding a phone
    /// number to the match does not move the person to a different record.
    /// </summary>
    // MD5 only turns a value into stable demo numbers here. It protects nothing, so its known weaknesses do not
    // matter - never use it for passwords, signatures or anything security related.
    private static Guid DeterministicId(CrmSyncRequest request) =>
        new(MD5.HashData(Encoding.UTF8.GetBytes($"{request.Record.EntityLogicalName}:{request.MatchKeys[0].Value.ToLowerInvariant()}")));

    /// <summary>
    /// A hash that does not move between runs - unlike <see cref="string.GetHashCode()"/>, which is
    /// randomised per process and would make the same contact look new one day and known the next.
    /// </summary>
    private static uint Stable(string value)
    {
        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes(value.ToLowerInvariant()));

        return BitConverter.ToUInt32(hash, 0);
    }
}
