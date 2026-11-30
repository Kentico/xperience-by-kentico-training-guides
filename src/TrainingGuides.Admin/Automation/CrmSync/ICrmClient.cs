namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>What to send to the CRM, and how it should behave when a matching record already exists.</summary>
/// <param name="Record">The attributes to write.</param>
/// <param name="MatchKeys">
/// Attribute logical names and values duplicate detection matches on, the e-mail address first
/// (see <see cref="DynamicsRecordBuilder.MatchKeys"/>). A record matching any of them counts as the same person.
/// Values are never logged.
/// </param>
/// <param name="DuplicateHandling">
/// One of the <c>DUPLICATE_</c> values from <see cref="SyncContactToDynamicsActionProperties"/>.
/// </param>
public record CrmSyncRequest(
    DynamicsRecord Record,
    IReadOnlyList<KeyValuePair<string, string>> MatchKeys,
    string DuplicateHandling);

/// <summary>What the CRM answered.</summary>
/// <param name="Result">One of the <see cref="CrmSyncResults"/> values.</param>
/// <param name="RecordId">The record's identifier in the CRM, when there is one.</param>
/// <param name="Reason">Why the call was skipped or failed. Written for a person reading the event log.</param>
public record CrmSyncOutcome(string Result, string? RecordId, string? Reason)
{
    public static CrmSyncOutcome Skipped(string reason) => new(CrmSyncResults.SKIPPED, null, reason);

    public static CrmSyncOutcome Failed(string reason) => new(CrmSyncResults.FAILED, null, reason);
}

/// <summary>
/// The boundary between the automation step and the CRM.
/// </summary>
/// <remarks>
/// The seam that makes this demo honest: <see cref="SimulatedDynamicsCrmClient"/> is the only
/// implementation, and a real one - a Dataverse <c>ServiceClient</c>, or the
/// <c>Kentico.Xperience.CRM.Dynamics</c> package this project already references - would be registered in
/// its place without the action, its properties or the process changing at all.
/// </remarks>
public interface ICrmClient
{
    Task<CrmSyncOutcome> Upsert(CrmSyncRequest request, CancellationToken cancellationToken);
}
