using Microsoft.AspNetCore.Mvc;
using TrainingGuides.Web.Features.DataProtection.Services;

namespace TrainingGuides.Web.Features.DataProtection.Controllers;

public class ConsentCodenameController(
    ICookieConsentService cookieConsentService)
    : Controller
{
    // Provides the name of the consent mapped to the Marketing cookie level
    [HttpGet("consent/marketing")]
    public async Task<IActionResult> MarketingConsent()
    {
        var cookieLevelConsentMapping = await cookieConsentService.GetCurrentMapping();
        string marketingConsent = cookieLevelConsentMapping?.MarketingConsentCodeName.FirstOrDefault() ?? string.Empty;
        return Json(marketingConsent);
    }
}
