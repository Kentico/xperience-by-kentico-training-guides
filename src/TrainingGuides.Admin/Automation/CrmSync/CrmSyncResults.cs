namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// The outcome vocabulary shared by the sync action, the result condition and the contact fields they
/// write.
/// </summary>
/// <remarks>
/// Four outcomes rather than a success flag, because a marketer branching a process cares which kind of
/// "not synced" happened: <see cref="SKIPPED"/> is a decision the step made on purpose (no consent, no
/// e-mail address, a duplicate left alone) and needs no retry, while <see cref="FAILED"/> is the CRM saying
/// no and is worth trying again.
/// </remarks>
public static class CrmSyncResults
{
    /// <summary>
    /// Custom columns on the Contact class. Addressed by name because system classes have no generated
    /// property for custom fields.
    /// </summary>
    public const string CONTACT_STATUS_FIELD_NAME = "TrainingGuidesContactCrmSyncStatus";

    /// <inheritdoc cref="CONTACT_STATUS_FIELD_NAME"/>
    public const string CONTACT_RECORD_ID_FIELD_NAME = "TrainingGuidesContactCrmRecordId";

    /// <inheritdoc cref="CONTACT_STATUS_FIELD_NAME"/>
    public const string CONTACT_SYNCED_ON_FIELD_NAME = "TrainingGuidesContactCrmSyncedOn";

    /// <summary>Matches the status column's size.</summary>
    public const int MAX_STATUS_LENGTH = 20;

    /// <summary>Matches the record id column's size.</summary>
    public const int MAX_RECORD_ID_LENGTH = 100;

    /// <summary>A new record was created in Dynamics.</summary>
    public const string CREATED = "Created";

    /// <summary>A record already existed and was updated in place.</summary>
    public const string UPDATED = "Updated";

    /// <summary>The step decided not to send anything. Not an error, and not worth retrying.</summary>
    public const string SKIPPED = "Skipped";

    /// <summary>The call to Dynamics failed. The retry branch exists for this one.</summary>
    public const string FAILED = "Failed";

    /// <summary>
    /// Treats an empty or whitespace stored value as no result. The <c>Set contact field value</c>
    /// automation step and manual edits in the admin UI both clear a text field to an empty string rather
    /// than to NULL, so every read goes through here.
    /// </summary>
    public static string? Normalize(string? result) =>
        string.IsNullOrWhiteSpace(result) ? null : result.Trim();

    /// <summary>Whether the contact reached Dynamics, however it got there.</summary>
    public static bool IsSuccess(string? result) => Normalize(result) is CREATED or UPDATED;

    /// <summary>Wording for logs and the activity title.</summary>
    public static string Describe(string? result) => Normalize(result) switch
    {
        CREATED => "created",
        UPDATED => "updated",
        SKIPPED => "skipped",
        FAILED => "failed",
        null => "not attempted",
        string other => other,
    };
}
