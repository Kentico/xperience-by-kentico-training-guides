namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// The CRM could not be reached or refused the call. This is the only exception the sync step treats as an expected
/// result; it records <see cref="CrmSyncResults.FAILED"/> so the process can retry.
/// </summary>
/// <remarks>
/// A dedicated type rather than <c>catch (Exception)</c>, so a bug in our own code is not reported as a CRM outage and
/// retried every hour. An unexpected exception ends the step instead: Xperience logs it and moves the contact on,
/// and the result condition, which then finds no result from this attempt, follows its false branch.
/// </remarks>
public sealed class CrmClientException(string message, Exception? innerException = null) : Exception(message, innerException);
