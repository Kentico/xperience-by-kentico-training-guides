namespace TrainingGuides.Web.Features.LeadScoring.Shared;

/// <summary>
/// Decides which contact field changes are worth telling automation about.
/// </summary>
/// <remarks>
/// This is the loop guard, and it lives on its own so it can be tested. Scoring a
/// contact saves the contact; saving a contact can start an automation; that
/// automation scores the contact. The only thing standing between that and an
/// endless loop is this method, which is a poor thing to leave untested inside an
/// event handler that needs a database to run.
/// </remarks>
public static class ContactFieldChangeFilter
{
    /// <summary>
    /// Removes the fields lead scoring writes itself from a list of changed fields.
    /// </summary>
    /// <param name="changedFields">Columns that changed in a contact save. May be null.</param>
    /// <returns>
    /// The changes somebody other than lead scoring made. Empty means this save was
    /// our own work and nothing should be told about it.
    /// </returns>
    public static IReadOnlyList<string> RemoveOwnWrites(IEnumerable<string>? changedFields) =>
        changedFields is null
            ? []
            : [.. changedFields
                .Where(field => !string.IsNullOrWhiteSpace(field))
                .Where(field => !LeadScoringConstants.AUTOMATION_WRITTEN_FIELDS.Contains(field))];
}
