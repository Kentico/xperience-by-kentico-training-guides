using CMS;
using CMS.Core;
using CMS.DataEngine;
using CMS.DataProtection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using TrainingGuides.Admin.Automation.CrmSync;

[assembly: RegisterModule(typeof(CrmConsentInstallerModule))]

namespace TrainingGuides.Admin.Automation.CrmSync;

/// <summary>
/// Creates the consent that gates the CRM sync, so the sample works on a fresh database without manual setup.
/// </summary>
/// <remarks>
/// <para>
/// Agreeing to marketing cookies is agreeing to be tracked, not to be handed to a sales team. The sync step
/// checks this separate consent instead (see <see cref="CrmSyncAutomationOptions.MarketingConsentCodeName"/>).
/// </para>
/// <para>
/// The installer only ever creates the consent. It never updates the text of an existing one: changing a consent's
/// text archives the old version, and agreements given to it would then refer to wording the visitor never saw
/// (see https://docs.kentico.com/api/configuration/consents).
/// </para>
/// </remarks>
public class CrmConsentInstaller(IInfoProvider<ConsentInfo> consentInfoProvider, ILogger<CrmConsentInstaller> logger)
{
    /// <summary>
    /// Code name of the consent. Stored with every agreement and referenced from configuration, so it must never change.
    /// </summary>
    public const string CONSENT_CODE_NAME = "TrainingGuides.CrmConsent";

    private const string CONSENT_DISPLAY_NAME = "Share my details with sales";

    // Content language code names of this project (see Languages in the admin UI)
    private const string ENGLISH = "en";
    private const string SPANISH = "es";


    /// <summary>
    /// Creates the consent unless a consent with <see cref="CONSENT_CODE_NAME"/> already exists.
    /// </summary>
    /// <returns><c>true</c> when the consent was created.</returns>
    public bool EnsureConsent()
    {
        if (consentInfoProvider.Get(CONSENT_CODE_NAME) is not null)
        {
            return false;
        }

        var consent = new ConsentInfo
        {
            ConsentName = CONSENT_CODE_NAME,
            ConsentDisplayName = CONSENT_DISPLAY_NAME,
        };

        consent.UpsertConsentText(ENGLISH,
            "I agree that my contact details and enquiry may be shared with the sales team.",
            "We pass your name, contact details and the answers you submit to our sales team's CRM so that a person "
                + "can follow up on your enquiry. You can withdraw this consent at any time on our privacy page.");

        consent.UpsertConsentText(SPANISH,
            "Acepto que mis datos de contacto y mi consulta se compartan con el equipo de ventas.",
            "Enviamos su nombre, sus datos de contacto y las respuestas que envíe al CRM de nuestro equipo de ventas "
                + "para que una persona pueda dar seguimiento a su consulta. Puede retirar este consentimiento en cualquier "
                + "momento en nuestra página de privacidad.");

        consentInfoProvider.Set(consent);

        logger.LogInformation("Created consent '{ConsentCodeName}' for the CRM sync automation step.", CONSENT_CODE_NAME);

        return true;
    }
}


/// <summary>
/// Runs <see cref="CrmConsentInstaller"/> when the application starts.
/// </summary>
internal sealed class CrmConsentInstallerModule : Module
{
    public CrmConsentInstallerModule()
        : base(nameof(CrmConsentInstallerModule))
    {
    }


    // OnInit, not OnPreInit: only OnInit can access the database
    // (see https://docs.kentico.com/documentation/developers-and-admins/customization/run-code-on-application-startup)
    protected override void OnInit(ModuleInitParameters parameters)
    {
        base.OnInit(parameters);

        var services = parameters.Services;
        var logger = services.GetRequiredService<ILogger<CrmConsentInstallerModule>>();

        try
        {
            ActivatorUtilities.CreateInstance<CrmConsentInstaller>(services).EnsureConsent();
        }
        catch (Exception exception)
        {
            // A missing consent makes the sync step skip every contact, which is visible and recoverable.
            // A failing startup is neither, so the error is logged rather than thrown.
            logger.LogError(exception, "Could not create consent '{ConsentCodeName}'.", CrmConsentInstaller.CONSENT_CODE_NAME);
        }
    }
}
