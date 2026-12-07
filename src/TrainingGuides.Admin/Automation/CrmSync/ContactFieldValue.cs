using System.Globalization;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Turns a raw contact column value into the text sent to the CRM.
/// </summary>
/// <remarks>
/// The output goes to another system and is read by people in other countries, so it never depends on the culture
/// of the server that ran the automation step.
/// </remarks>
public static class ContactFieldValue
{
    /// <summary>
    /// Returns the value as text, or <c>null</c> when there is nothing worth sending.
    /// </summary>
    /// <remarks>
    /// Whitespace-only text counts as empty. The admin UI and the <c>Set contact field value</c> step can leave a text
    /// field holding spaces, and sending those would put an empty-looking line into the CRM record.
    /// </remarks>
    public static string? ToText(object? value) => value switch
    {
        null => null,
        string text => string.IsNullOrWhiteSpace(text) ? null : text.Trim(),
        DateTime date => date.ToString("o", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => ToText(value.ToString()),
    };
}
