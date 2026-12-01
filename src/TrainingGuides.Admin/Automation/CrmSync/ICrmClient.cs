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
/// implementation, and a real one - for example built on the Dataverse <c>ServiceClient</c> - would be registered
/// in its place without the action, its properties or the process changing at all.
/// </remarks>
public interface ICrmClient
{
    /// <summary>
    /// Creates or updates the record, or leaves it alone, as <see cref="CrmSyncRequest.DuplicateHandling"/> says.
    /// </summary>
    /// <exception cref="CrmClientException">
    /// The CRM could not be reached or refused the call. Implementations wrap their transport errors
    /// (HTTP failures, timeouts, throttling) in this type and let anything else - a bug - propagate.
    /// </exception>
    Task<CrmSyncOutcome> Upsert(CrmSyncRequest request, CancellationToken cancellationToken);
}


/// <summary>
/// The CRM could not be reached or refused the call. This is the only exception the sync step treats as an expected
/// result; it records <see cref="CrmSyncResults.FAILED"/> so the process can retry.
/// </summary>
/// <remarks>
/// A dedicated type rather than <c>catch (Exception)</c>, so a bug in our own code is not reported as a CRM outage and
/// retried every hour. An unexpected exception ends the step instead: Xperience logs it and moves the contact on,
/// and the result condition, which then finds no result from this attempt, follows its false branch.
/// </remarks>
public class CrmClientException(string message, Exception? innerException = null) : Exception(message, innerException);
