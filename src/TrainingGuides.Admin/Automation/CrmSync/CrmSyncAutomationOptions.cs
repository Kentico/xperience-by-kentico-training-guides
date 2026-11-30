namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Environment-specific configuration for the CRM sync automation action, bound from the
/// <c>TrainingGuides:CrmSyncAutomation</c> configuration section.
/// </summary>
/// <remarks>
/// Bound by <see cref="CrmSyncAutomationOptionsSetup"/>. This section belongs to the automation step only.
/// <para>
/// Everything here is a deployment concern - credentials, the organization URL, which sales teams exist -
/// so none of it appears in the step's properties, where it would be copied into every process and end up
/// in continuous integration files.
/// </para>
/// </remarks>
public class CrmSyncAutomationOptions
{
    public const string SECTION_NAME = "TrainingGuides:CrmSyncAutomation";

    /// <summary>
    /// Set to false to make every sync step a no-op that records <c>Skipped</c> - useful in environments
    /// that share a database with production but must not talk to the CRM.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The Dataverse environment URL, recorded in logs so a demo shows where records would land.</summary>
    public string OrganizationUrl { get; set; } = string.Empty;

    /// <summary>Entra tenant of the Dataverse environment. Never read by the simulator.</summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>Application (client) id of the Entra app registration used for server-to-server auth.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Client secret for <see cref="ClientId"/>. Belongs in user secrets or a key vault, not here.</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>
    /// The owning teams a marketer can route a record to, offered by
    /// <see cref="DynamicsOwningTeamOptionsProvider"/>. Team names are environment data - they differ
    /// between the sandbox and production Dataverse environments - so they are configured rather than
    /// compiled in.
    /// </summary>
    public string[] OwningTeams { get; set; } = [];

    /// <summary>
    /// Code name of the consent that gates the sync when the step asks for consent. The default is the
    /// consent created by <see cref="CrmConsentInstaller"/> rather than the marketing cookie consent - agreeing
    /// to be tracked is not agreeing to be contacted by sales.
    /// </summary>
    public string MarketingConsentCodeName { get; set; } = CrmConsentInstaller.CONSENT_CODE_NAME;

    public CrmSyncSimulationOptions Simulation { get; set; } = new();
}

/// <summary>
/// Controls the stand-in for Dynamics. This is a sample project, so no request ever leaves the application;
/// these knobs shape what the pretend CRM answers.
/// </summary>
public class CrmSyncSimulationOptions
{
    /// <summary>
    /// Always true in this project - there is no other <see cref="ICrmClient"/> implementation. Kept as a
    /// switch so the seam is visible: a real client would be selected here.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Pretend round-trip time, so a demo does not look implausibly instant.</summary>
    public int LatencyMs { get; set; } = 250;

    /// <summary>
    /// How often the pretend CRM already holds a matching record, which is what makes the difference
    /// between a <c>Created</c> and an <c>Updated</c> outcome visible in a demo. Decided from a hash of the
    /// match value, so the same contact answers the same way on every run.
    /// </summary>
    public int ExistingRecordRatePercent { get; set; } = 25;

    /// <summary>
    /// How often the call fails. Unlike the existing-record decision this one is genuinely random, so a
    /// retry after a <c>Wait</c> step has a chance of succeeding - which is the point of demoing the
    /// failure branch at all. Raise it to demo that branch.
    /// </summary>
    public int FailureRatePercent { get; set; }
}
