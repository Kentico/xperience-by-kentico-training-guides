using System.Globalization;
using System.Text;

using CMS.ContactManagement;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Everything the builder needs about one person, gathered by the action so the builder stays free of
/// queries and is readable as a mapping.
/// </summary>
/// <param name="Contact">The contact being synced, as plain values.</param>
/// <param name="FormDisplayName">Display name of the form that started the process, when there was one.</param>
/// <param name="SubmittedOn">When the form was submitted, in the server's local time.</param>
/// <param name="FormAnswers">Field labels and values from the submission, already filtered of system fields.</param>
/// <param name="ActivitySummary">A counts-only sentence about recent behaviour. Carries no page titles.</param>
/// <param name="HasMarketingConsent">Whether the contact agreed to marketing communication.</param>
public record CrmSyncSubject(
    CrmContactProfile Contact,
    string? FormDisplayName,
    DateTime? SubmittedOn,
    IReadOnlyList<LabelledValue> FormAnswers,
    string? ActivitySummary,
    bool HasMarketingConsent)
{
    /// <summary>
    /// Labels and values of the contact fields the step was asked to include, for example a value an earlier
    /// <c>Set contact field value</c> step stored. Empty when the step includes none.
    /// </summary>
    public IReadOnlyList<LabelledValue> ContactFields { get; init; } = [];

    /// <summary>
    /// When the subject was gathered, in server local time. Stands in for <see cref="SubmittedOn"/> when the process
    /// was not started by a form. Passed in rather than read from the clock, so the builder stays a pure function.
    /// </summary>
    public required DateTime PreparedOn { get; init; }
}

/// <summary>
/// The contact fields the builder maps, copied out of <see cref="ContactInfo"/>.
/// </summary>
/// <remarks>
/// A plain record instead of <see cref="ContactInfo"/> itself, so the builder does not need the Xperience runtime:
/// it can be unit tested with plain values, and it cannot accidentally load data.
/// Property names match <see cref="ContactInfo"/>, so the mapping below reads the same as it would on the real object.
/// </remarks>
public record CrmContactProfile(
    string? ContactFirstName,
    string? ContactLastName,
    string? ContactEmail,
    string? ContactJobTitle = null,
    string? ContactMobilePhone = null,
    string? ContactBusinessPhone = null,
    string? ContactAddress1 = null,
    string? ContactCity = null,
    string? ContactZIP = null,
    string? ContactCompanyName = null)
{
    public static CrmContactProfile From(ContactInfo contact) => new(
        contact.ContactFirstName,
        contact.ContactLastName,
        contact.ContactEmail,
        contact.ContactJobTitle,
        contact.ContactMobilePhone,
        contact.ContactBusinessPhone,
        contact.ContactAddress1,
        contact.ContactCity,
        contact.ContactZIP,
        contact.ContactCompanyName);
}

/// <summary>
/// Turns a contact and a marketer's choices into the record that would be sent to Dynamics 365.
/// </summary>
/// <remarks>
/// The whole mapping lives here, in one readable pass, because this is the piece a developer extending the
/// demo will want to change first - add a column to the Dataverse solution and there is exactly one place
/// to fill it.
/// <para>
/// The tidying is deliberately the kind a marketer would ask for and can predict: names typed in one case,
/// phone numbers in one shape, blanks dropped rather than sent as empty strings, and values cut to the
/// column length so Dynamics rejects nothing. It never invents a value it was not given.
/// </para>
/// </remarks>
public static class DynamicsRecordBuilder
{
    /// <summary>Most <c>Label: value</c> lines written into one text attribute.</summary>
    private const int MAX_LABELLED_LINES = 25;

    // Takes the step's properties class directly: a separate "mapping options" type would only copy the same values
    public static DynamicsRecord Build(CrmSyncSubject subject, SyncContactToDynamicsActionProperties properties)
    {
        bool isLead = properties.RecordType != SyncContactToDynamicsActionProperties.RECORD_TYPE_CONTACT;
        bool tidy = properties.TidyUpValues;

        var contact = subject.Contact;
        var attributes = new Dictionary<string, object?>();

        void Add(string attribute, object? value)
        {
            if (value is string text)
            {
                text = Clean(text);

                if (text.Length == 0)
                {
                    return;
                }

                value = Truncate(attribute, text);
            }

            if (value is not null)
            {
                attributes[attribute] = value;
            }
        }

        if (isLead)
        {
            Add(DynamicsSchema.SUBJECT, Resolve(properties.Topic, subject, properties));
        }

        if (properties.IncludeProfileDetails)
        {
            Add(DynamicsSchema.FIRST_NAME, PersonName(contact.ContactFirstName, tidy));
            Add(DynamicsSchema.LAST_NAME, PersonName(contact.ContactLastName, tidy));
            Add(DynamicsSchema.JOB_TITLE, contact.ContactJobTitle);
            Add(DynamicsSchema.MOBILE_PHONE, Phone(contact.ContactMobilePhone, tidy));
            Add(DynamicsSchema.BUSINESS_PHONE, Phone(contact.ContactBusinessPhone, tidy));
            Add(DynamicsSchema.ADDRESS_LINE_1, contact.ContactAddress1);
            Add(DynamicsSchema.ADDRESS_CITY, contact.ContactCity);
            Add(DynamicsSchema.ADDRESS_POSTAL_CODE, contact.ContactZIP);
        }
        else
        {
            // Without a name there is nothing for sales to greet the person by, so the name travels even
            // when the rest of the profile does not.
            Add(DynamicsSchema.FIRST_NAME, PersonName(contact.ContactFirstName, tidy));
            Add(DynamicsSchema.LAST_NAME, PersonName(contact.ContactLastName, tidy));
        }

        Add(DynamicsSchema.EMAIL, contact.ContactEmail?.ToLowerInvariant());

        if (isLead)
        {
            // Dynamics treats a lead as a company enquiry, so a lead with no company reads oddly in the
            // sales views. The fallback is the marketer's wording, not ours.
            Add(DynamicsSchema.COMPANY_NAME,
                Clean(contact.ContactCompanyName) is { Length: > 0 } company ? company : properties.CompanyFallback);

            Add(DynamicsSchema.LEAD_QUALITY_CODE, OptionSet(DynamicsSchema.LeadQualityCodes, properties.Rating));
        }

        Add(DynamicsSchema.LEAD_SOURCE_CODE, OptionSet(DynamicsSchema.LeadSourceCodes, properties.LeadSource));

        if (properties.OwningTeam != SyncContactToDynamicsActionProperties.OWNING_TEAM_ROUTING_RULES)
        {
            Add(DynamicsSchema.OWNING_TEAM, properties.OwningTeam);
        }

        if (!subject.HasMarketingConsent && properties.MarkDoNotBulkEmailWithoutConsent)
        {
            Add(DynamicsSchema.DO_NOT_BULK_EMAIL, true);
        }

        Add(DynamicsSchema.TG_SOURCE_FORM, subject.FormDisplayName);
        Add(DynamicsSchema.TG_ORIGINATING_CAMPAIGN, properties.OriginatingCampaign);
        Add(DynamicsSchema.TG_KEYWORDS, Keywords(properties.Keywords));

        if (properties.IncludeActivitySummary)
        {
            Add(DynamicsSchema.TG_ACTIVITY_SUMMARY, subject.ActivitySummary);
        }

        if (properties.IncludeFormAnswers)
        {
            Add(DynamicsSchema.TG_FORM_ANSWERS, LabelledLines(subject.FormAnswers));
        }

        // One text column for any selection, so a marketer can add a contact field without a matching Dataverse column
        Add(DynamicsSchema.TG_CONTACT_DETAILS, LabelledLines(subject.ContactFields));

        Add(DynamicsSchema.DESCRIPTION, Resolve(properties.Note, subject, properties));

        return new DynamicsRecord(
            isLead ? DynamicsSchema.LEAD_LOGICAL_NAME : DynamicsSchema.CONTACT_LOGICAL_NAME,
            isLead ? DynamicsSchema.LEAD_ENTITY_SET : DynamicsSchema.CONTACT_ENTITY_SET,
            attributes);
    }

    /// <summary>
    /// The attributes the CRM's duplicate detection matches on, chosen by the step's <i>Recognize them by</i> setting.
    /// </summary>
    /// <remarks>
    /// The e-mail address always comes first, because the action never syncs a contact without one. The mobile
    /// number is formatted the same way <see cref="Build"/> formats it, so the CRM matches on the value it stores.
    /// </remarks>
    public static IReadOnlyList<CrmMatchKey> MatchKeys(
        CrmContactProfile contact,
        SyncContactToDynamicsActionProperties properties)
    {
        var keys = new List<CrmMatchKey>
        {
            new(DynamicsSchema.EMAIL, Clean(contact.ContactEmail).ToLowerInvariant()),
        };

        string mobile = Phone(contact.ContactMobilePhone, properties.TidyUpValues);

        if (properties.MatchOn == SyncContactToDynamicsActionProperties.MATCH_ON_EMAIL_OR_PHONE && mobile.Length > 0)
        {
            keys.Add(new(DynamicsSchema.MOBILE_PHONE, mobile));
        }

        return keys;
    }

    /// <summary>
    /// Fills the handful of placeholders the Topic and Note fields accept. An unknown placeholder is left
    /// as typed rather than blanked, so a marketer sees their mistake in the record instead of losing the
    /// text.
    /// </summary>
    public static string Resolve(
        string? template,
        CrmSyncSubject subject,
        SyncContactToDynamicsActionProperties properties)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            return string.Empty;
        }

        var contact = subject.Contact;

        return template
            .Replace("{FormName}", subject.FormDisplayName ?? "the website", StringComparison.OrdinalIgnoreCase)
            .Replace("{ContactName}", ContactName(contact, properties.TidyUpValues), StringComparison.OrdinalIgnoreCase)
            .Replace("{SubmittedOn}", (subject.SubmittedOn ?? subject.PreparedOn).ToString("d MMMM yyyy", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
            .Trim();
    }

    private static string ContactName(CrmContactProfile contact, bool tidy)
    {
        string name = string.Join(' ', new[]
        {
            PersonName(contact.ContactFirstName, tidy),
            PersonName(contact.ContactLastName, tidy),
        }.Where(part => part.Length > 0));

        return name.Length > 0 ? name : "this person";
    }

    /// <summary>
    /// Capitalizes a name that arrived in one case, which is what a form gives you when somebody types
    /// fast. A name that already mixes case is left alone - McDonald and van der Berg know their own names
    /// better than a title-caser does.
    /// </summary>
    private static string PersonName(string? value, bool tidy)
    {
        string name = Clean(value);

        if (!tidy || name.Length == 0)
        {
            return name;
        }

        bool oneCase = name == name.ToLowerInvariant() || name == name.ToUpperInvariant();

        return oneCase
            ? CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.ToLowerInvariant())
            : name;
    }

    /// <summary>
    /// Puts North American numbers into one shape so the CRM's dialer and the duplicate detection rules
    /// see the same string every time. Anything that is not ten or eleven digits is left as typed - an
    /// international number reformatted by guesswork is worse than an untidy one.
    /// </summary>
    private static string Phone(string? value, bool tidy)
    {
        string phone = Clean(value);

        if (!tidy || phone.Length == 0)
        {
            return phone;
        }

        string digits = new(phone.Where(char.IsDigit).ToArray());

        if (digits.Length == 11 && digits[0] == '1')
        {
            digits = digits[1..];
        }

        return digits.Length == 10
            ? $"+1 ({digits[..3]}) {digits[3..6]}-{digits[6..]}"
            : phone;
    }

    private static string Keywords(string? value) =>
        string.Join(", ", Clean(value)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private static string LabelledLines(IReadOnlyList<LabelledValue> answers)
    {
        if (answers.Count == 0)
        {
            return string.Empty;
        }

        var text = new StringBuilder();

        foreach (var answer in answers.Take(MAX_LABELLED_LINES))
        {
            text.Append(answer.Label).Append(": ").AppendLine(answer.Value);
        }

        return text.ToString().TrimEnd();
    }

    private static int? OptionSet(IReadOnlyDictionary<string, int> optionSet, string? codeName) =>
        codeName is not null && optionSet.TryGetValue(codeName, out int value) ? value : null;

    private static string Clean(string? value) => value?.Trim() ?? string.Empty;

    private static string Truncate(string attribute, string value) =>
        DynamicsSchema.MaxLengths.TryGetValue(attribute, out int max) && value.Length > max
            ? value[..max]
            : value;
}
