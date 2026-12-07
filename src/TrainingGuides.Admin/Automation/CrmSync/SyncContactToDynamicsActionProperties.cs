using CMS.Automation;

using Kentico.Xperience.Admin.Base.FormAnnotations;
using Kentico.Xperience.Admin.Base.Forms;

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// What a marketer decides about one sync step.
/// </summary>
/// <remarks>
/// Everything here is a marketing decision - which kind of record to open, how warm the lead is, who picks
/// it up, what to say about it. Nothing here is a credential, an endpoint or a field mapping: those live in
/// <see cref="CrmSyncAutomationOptions"/>, because they belong to the environment rather than to the
/// journey, and step properties travel into continuous integration files.
/// </remarks>
[FormCategory(Label = "Dynamics record", Order = 100)]
[FormCategory(Label = "Ownership", Order = 200)]
[FormCategory(Label = "Duplicates", Order = 300)]
[FormCategory(Label = "Information to include", Order = 400)]
[FormCategory(Label = "Notes and formatting", Order = 500)]
[FormCategory(Label = "Consent", Order = 600)]
[FormCategory(Label = "Record keeping", Order = 700, Collapsible = true, IsCollapsed = true)]
public class SyncContactToDynamicsActionProperties : IAutomationActionProperties
{
    public const string RECORD_TYPE_LEAD = "lead";
    public const string RECORD_TYPE_CONTACT = "contact";

    public const string DUPLICATE_UPDATE = "update";
    public const string DUPLICATE_SKIP = "skip";
    public const string DUPLICATE_CREATE = "create";

    public const string MATCH_ON_EMAIL = "email";
    public const string MATCH_ON_EMAIL_OR_PHONE = "email-or-phone";

    /// <summary>
    /// Send no owner and let the Dynamics assignment rules place the record. Not an empty string, so the
    /// drop-down has a real option to show rather than an empty first row.
    /// </summary>
    public const string OWNING_TEAM_ROUTING_RULES = "routing-rules";

    /// <summary>
    /// The placeholders <see cref="Topic"/> and <see cref="Note"/> accept. Kept short on purpose: a
    /// marketer should not have to learn a macro language to title a lead.
    /// </summary>
    public const string PLACEHOLDER_HELP =
        "You can use {FormName}, {ContactName} and {SubmittedOn}.";

    // Dynamics record

    [DropDownComponent(Label = "Create in Dynamics as", Order = 110,
        Options = $"{RECORD_TYPE_LEAD};Lead\n" +
            $"{RECORD_TYPE_CONTACT};Contact",
        ExplanationText = "A lead is someone sales still has to qualify. Use a contact for people who are " +
            "already customers, such as newsletter sign-ups from existing members.")]
    public string RecordType { get; set; } = RECORD_TYPE_LEAD;

    [TextInputComponent(Label = "Topic", Order = 120,
        ExplanationText = "The title sales sees in their lead list. " + PLACEHOLDER_HELP)]
    [VisibleIfEqualTo(nameof(RecordType), RECORD_TYPE_LEAD)]
    [RequiredValidationRule]
    [MaxLengthValidationRule(300)]
    public string Topic { get; set; } = "Website enquiry - {FormName}";

    [DropDownComponent(Label = "Lead source", Order = 130,
        Options = "web;Web\n" +
            "advertisement;Advertisement\n" +
            "employee-referral;Employee referral\n" +
            "external-referral;External referral\n" +
            "partner;Partner\n" +
            "public-relations;Public relations\n" +
            "seminar;Seminar\n" +
            "trade-show;Trade show\n" +
            "word-of-mouth;Word of mouth\n" +
            "other;Other",
        ExplanationText = "Where the enquiry came from, as Dynamics reports it.")]
    public string LeadSource { get; set; } = "web";

    [DropDownComponent(Label = "Rating", Order = 140,
        Options = "hot;Hot\n" +
            "warm;Warm\n" +
            "cold;Cold",
        ExplanationText = "How ready to buy this enquiry is. Set it per form: a mortgage application is " +
            "hot, a newsletter sign-up is not.")]
    [VisibleIfEqualTo(nameof(RecordType), RECORD_TYPE_LEAD)]
    public string Rating { get; set; } = "warm";

    [TextInputComponent(Label = "Originating campaign", Order = 150,
        ExplanationText = "Optional. The campaign name sales should see against the record.")]
    [MaxLengthValidationRule(100)]
    public string OriginatingCampaign { get; set; } = string.Empty;

    // Ownership

    [DropDownComponent(Label = "Assign to", Order = 210,
        DataProviderType = typeof(DynamicsOwningTeamOptionsProvider),
        ExplanationText = "The team that picks the record up. Leave it to Dynamics unless this journey " +
            "should always land with one team.")]
    public string OwningTeam { get; set; } = OWNING_TEAM_ROUTING_RULES;

    // Duplicates

    [DropDownComponent(Label = "When the person is already in Dynamics", Order = 310,
        Options = $"{DUPLICATE_UPDATE};Update the record they already have\n" +
            $"{DUPLICATE_SKIP};Leave it alone and do nothing\n" +
            $"{DUPLICATE_CREATE};Create a second record anyway",
        ExplanationText = "Updating is almost always right. Creating a second record is for campaigns " +
            "that sales wants tracked separately. With this option, a retry after a failed attempt can " +
            "create the record twice if the first attempt reached Dynamics after all.")]
    public string DuplicateHandling { get; set; } = DUPLICATE_UPDATE;

    [DropDownComponent(Label = "Recognize them by", Order = 320,
        Options = $"{MATCH_ON_EMAIL};E-mail address\n" +
            $"{MATCH_ON_EMAIL_OR_PHONE};E-mail address or mobile number",
        ExplanationText = "Contacts without an e-mail address are never synced, whichever option you pick.")]
    public string MatchOn { get; set; } = MATCH_ON_EMAIL;

    // Information to include

    [CheckBoxComponent(Label = "Profile details - name, phone, job title, address", Order = 410)]
    public bool IncludeProfileDetails { get; set; } = true;

    [CheckBoxComponent(Label = "The answers they gave on the form", Order = 420,
        ExplanationText = "Everything they filled in, so sales can open the record and read the enquiry.")]
    public bool IncludeFormAnswers { get; set; } = true;

    [GeneralSelectorComponent(
        dataProviderType: typeof(ContactFieldSelectorDataProvider),
        Label = "Include contact fields",
        Placeholder = "Choose contact fields",
        Order = 440,
        ExplanationText = "Values stored on the contact, for example by an earlier Set contact field value step. " +
            "Sent as one line per field, labelled with the field's caption.")]
    public IEnumerable<string> IncludedContactFields { get; set; } = [];

    [CheckBoxComponent(Label = "A summary of their recent activity", Order = 450,
        ExplanationText = "Counts of pages viewed and forms submitted in the last 30 days. No page titles.")]
    public bool IncludeActivitySummary { get; set; }

    // Notes and formatting

    [TextAreaComponent(Label = "Note to add to the record", Order = 510,
        ExplanationText = "Written into the record's description, where sales reads it first. " + PLACEHOLDER_HELP)]
    [MaxLengthValidationRule(2000)]
    public string Note { get; set; } = string.Empty;

    [TextInputComponent(Label = "Keywords", Order = 520,
        ExplanationText = "Comma separated. Kept alongside the record so sales can filter on them, " +
            "for example mortgage, first-time-buyer.")]
    [MaxLengthValidationRule(250)]
    public string Keywords { get; set; } = string.Empty;

    [CheckBoxComponent(Label = "Tidy values up before sending", Order = 530,
        ExplanationText = "Capitalizes names typed in all caps or all lower case, puts phone numbers in " +
            "one format, drops blanks, and shortens anything longer than the Dynamics column allows.")]
    public bool TidyUpValues { get; set; } = true;

    [TextInputComponent(Label = "Company name to use when we do not know theirs", Order = 540,
        ExplanationText = "Dynamics expects a company on every lead. Leave blank to send none.")]
    [MaxLengthValidationRule(100)]
    public string CompanyFallback { get; set; } = "Individual";

    // Consent

    [CheckBoxComponent(Label = "Only sync people who agreed to marketing communication", Order = 610,
        ExplanationText = "People who have not agreed are skipped, and the step records why.")]
    public bool RequireMarketingConsent { get; set; } = true;

    [CheckBoxComponent(Label = "Mark them as do-not-bulk-e-mail in Dynamics when they have not agreed", Order = 620,
        ExplanationText = "Keeps sales able to reply to an enquiry while keeping the person out of " +
            "marketing lists in the CRM.")]
    [VisibleIfFalse(nameof(RequireMarketingConsent))]
    public bool MarkDoNotBulkEmailWithoutConsent { get; set; } = true;

    // Record keeping

    [CheckBoxComponent(Label = "Record this sync in the contact's activity log", Order = 710,
        ExplanationText = "Adds a CRM sync activity next to their page views and form submissions. To start " +
            "another process after the sync, use the Log custom activity step instead.")]
    public bool LogActivity { get; set; } = true;
}
