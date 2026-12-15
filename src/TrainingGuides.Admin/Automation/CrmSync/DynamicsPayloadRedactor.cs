using System.Text.Json;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Renders a record as the JSON body a Dataverse Web API call would carry, with every personal value
/// replaced by a marker.
/// </summary>
/// <remarks>
/// The point of logging the payload is to show a developer or an auditor what the integration sends and to
/// prove a mapping is right. None of that needs the values themselves, and an event log is a poor place to
/// keep a copy of somebody's e-mail address and home address - it is retained on its own schedule, read by
/// people who have no business reading contact data, and untouched by a personal data erasure request.
/// <para>
/// So the shape is kept and the content is not: attribute names, option set codes, booleans and value
/// lengths survive, everything a person could be identified by does not.
/// </para>
/// </remarks>
public static class DynamicsPayloadRedactor
{
    /// <summary>
    /// Attributes whose values identify a person. Free text is here too - a note or a form answer can
    /// contain anything, so it is never logged on the assumption that it does not.
    /// </summary>
    private static readonly HashSet<string> personalAttributes = new(StringComparer.OrdinalIgnoreCase)
    {
        DynamicsSchema.SUBJECT,
        DynamicsSchema.FIRST_NAME,
        DynamicsSchema.LAST_NAME,
        DynamicsSchema.COMPANY_NAME,
        DynamicsSchema.JOB_TITLE,
        DynamicsSchema.EMAIL,
        DynamicsSchema.MOBILE_PHONE,
        DynamicsSchema.BUSINESS_PHONE,
        DynamicsSchema.DESCRIPTION,
        DynamicsSchema.ADDRESS_LINE_1,
        DynamicsSchema.ADDRESS_CITY,
        DynamicsSchema.ADDRESS_POSTAL_CODE,
        DynamicsSchema.ADDRESS_COUNTRY,
        DynamicsSchema.TG_FORM_ANSWERS,
        DynamicsSchema.TG_CONTACT_DETAILS,
    };

    private static readonly JsonSerializerOptions serializerOptions = new() { WriteIndented = true };

    public static string Redact(DynamicsRecord record)
    {
        var attributes = record.Attributes.ToDictionary(
            attribute => attribute.Key,
            attribute => personalAttributes.Contains(attribute.Key)
                ? Marker(attribute.Value)
                : attribute.Value);

        return JsonSerializer.Serialize(
            new Dictionary<string, object?>
            {
                ["entitySet"] = record.EntitySetName,
                ["attributeCount"] = record.Attributes.Count,
                ["attributes"] = attributes,
            },
            serializerOptions);
    }

    /// <summary>
    /// What is left of a personal value: that it was set, and how long it was. The length is what makes a
    /// truncation or an empty template visible without the value.
    /// </summary>
    private static string Marker(object? value) => value switch
    {
        string text => $"[redacted: {text.Length} chars]",
        null => "[redacted: empty]",
        _ => "[redacted]",
    };
}
