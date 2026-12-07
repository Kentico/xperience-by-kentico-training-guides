namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// One record on its way to Dynamics 365, in the shape the Dataverse Web API takes: a set of attributes
/// keyed by logical name.
/// </summary>
/// <remarks>
/// A dictionary rather than the early-bound <c>Lead</c> and <c>Contact</c> classes from the Kentico
/// Dynamics CRM integration package. Those exist in this project, but binding the automation step to them
/// would tie a demo component to that package's schema version, and the flat attribute bag is what the
/// redacted payload log needs to print anyway - it reads like the JSON body a real POST would carry.
/// </remarks>
/// <param name="EntityLogicalName">Dataverse table logical name, e.g. <c>lead</c>.</param>
/// <param name="EntitySetName">Dataverse entity set used in the Web API path, e.g. <c>leads</c>.</param>
/// <param name="Attributes">Attribute logical names to values, in the order they were built.</param>
public record DynamicsRecord(
    string EntityLogicalName,
    string EntitySetName,
    IReadOnlyDictionary<string, object?> Attributes);

/// <summary>
/// Dataverse logical names and option set values for the two tables this project writes to.
/// </summary>
/// <remarks>
/// These are the out-of-the-box names and codes from the Dynamics 365 Sales schema, so a payload logged by
/// the simulator can be compared against a real environment without translation.
/// </remarks>
public static class DynamicsSchema
{
    public const string LEAD_LOGICAL_NAME = "lead";
    public const string LEAD_ENTITY_SET = "leads";

    public const string CONTACT_LOGICAL_NAME = "contact";
    public const string CONTACT_ENTITY_SET = "contacts";

    public const string SUBJECT = "subject";
    public const string FIRST_NAME = "firstname";
    public const string LAST_NAME = "lastname";
    public const string COMPANY_NAME = "companyname";
    public const string JOB_TITLE = "jobtitle";
    public const string EMAIL = "emailaddress1";
    public const string MOBILE_PHONE = "mobilephone";
    public const string BUSINESS_PHONE = "telephone1";
    public const string DESCRIPTION = "description";
    public const string LEAD_SOURCE_CODE = "leadsourcecode";
    public const string LEAD_QUALITY_CODE = "leadqualitycode";
    public const string DO_NOT_BULK_EMAIL = "donotbulkemail";
    public const string OWNING_TEAM = "owningteam";
    public const string ADDRESS_LINE_1 = "address1_line1";
    public const string ADDRESS_CITY = "address1_city";
    public const string ADDRESS_POSTAL_CODE = "address1_postalcode";
    public const string ADDRESS_COUNTRY = "address1_country";

    /// <summary>Custom attributes a Training guides Dataverse solution would add, prefixed as a publisher would.</summary>
    public const string TG_SOURCE_FORM = "tg_sourceform";

    /// <inheritdoc cref="TG_SOURCE_FORM"/>
    public const string TG_ORIGINATING_CAMPAIGN = "tg_originatingcampaign";

    /// <inheritdoc cref="TG_SOURCE_FORM"/>
    public const string TG_ACTIVITY_SUMMARY = "tg_recentactivity";

    /// <inheritdoc cref="TG_SOURCE_FORM"/>
    public const string TG_KEYWORDS = "tg_keywords";

    /// <inheritdoc cref="TG_SOURCE_FORM"/>
    public const string TG_FORM_ANSWERS = "tg_formanswers";

    /// <summary>
    /// The contact fields a marketer picked in the step, one <c>Label: value</c> line each.
    /// </summary>
    public const string TG_CONTACT_DETAILS = "tg_contactdetails";

    /// <summary>Maximum lengths of the columns this project writes, stock Dynamics 365 sizes where they apply.</summary>
    public static readonly IReadOnlyDictionary<string, int> MaxLengths = new Dictionary<string, int>
    {
        [SUBJECT] = 300,
        [FIRST_NAME] = 50,
        [LAST_NAME] = 50,
        [COMPANY_NAME] = 100,
        [JOB_TITLE] = 100,
        [EMAIL] = 100,
        [MOBILE_PHONE] = 50,
        [BUSINESS_PHONE] = 50,
        [DESCRIPTION] = 2000,
        [ADDRESS_LINE_1] = 250,
        [ADDRESS_CITY] = 80,
        [ADDRESS_POSTAL_CODE] = 20,
        [ADDRESS_COUNTRY] = 80,
        [TG_SOURCE_FORM] = 100,
        [TG_ORIGINATING_CAMPAIGN] = 100,
        [TG_ACTIVITY_SUMMARY] = 2000,
        [TG_KEYWORDS] = 250,
        [TG_FORM_ANSWERS] = 2000,
        [TG_CONTACT_DETAILS] = 2000,
    };

    /// <summary>
    /// The stock <c>leadsourcecode</c> option set. The step stores the code name; the integer is what
    /// Dataverse takes.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, int> LeadSourceCodes = new Dictionary<string, int>
    {
        ["advertisement"] = 1,
        ["employee-referral"] = 2,
        ["external-referral"] = 3,
        ["partner"] = 4,
        ["public-relations"] = 5,
        ["seminar"] = 6,
        ["trade-show"] = 7,
        ["web"] = 8,
        ["word-of-mouth"] = 9,
        ["other"] = 10,
    };

    /// <summary>The stock <c>leadqualitycode</c> option set.</summary>
    public static readonly IReadOnlyDictionary<string, int> LeadQualityCodes = new Dictionary<string, int>
    {
        ["hot"] = 1,
        ["warm"] = 2,
        ["cold"] = 3,
    };
}
