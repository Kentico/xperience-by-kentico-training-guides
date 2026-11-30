using CMS.Automation;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// What the last sync step in this process decided, so the result condition can branch on it without
/// re-reading the contact.
/// </summary>
/// <remarks>
/// Carries no personal data - an outcome, a record identifier and a timestamp. That matters here because
/// process data is persisted as JSON and survives <c>Wait</c> steps, application restarts and
/// redeployments, so anything put in it lives as long as the process instance does.
/// <para>
/// A process with two sync steps shares one instance of this: the second write overwrites the first. That
/// is the right behaviour for the retry pattern this was built for, where a condition should always read
/// the most recent attempt.
/// </para>
/// </remarks>
public class CrmSyncResultData : IAutomationProcessData
{
    public static string Identifier => "TrainingGuides.CrmSyncResultData";

    /// <summary>One of the <see cref="CrmSyncResults"/> values.</summary>
    public string Result { get; set; } = string.Empty;

    /// <summary>The Dynamics record identifier, when the sync produced one.</summary>
    public string? RecordId { get; set; }

    /// <summary>Which Dynamics table the record went to - <c>lead</c> or <c>contact</c>.</summary>
    public string RecordType { get; set; } = string.Empty;

    /// <summary>When the attempt ran.</summary>
    public DateTime AttemptedOn { get; set; }

    /// <summary>Why the attempt was skipped or failed. Written for a person, never for a branch.</summary>
    public string? Reason { get; set; }
}
