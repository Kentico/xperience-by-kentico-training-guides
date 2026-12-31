using CMS.ContentEngine;
using CMS.DataEngine;
using Kentico.Content.Web.Mvc.Routing;
using Microsoft.AspNetCore.Mvc;
using TrainingGuides.Web.Features.Shared.Services;

namespace TrainingGuides.Web.Features.Languages;
public class LanguageDropdownViewComponent : ViewComponent
{
    private readonly IInfoProvider<ContentLanguageInfo> contentLanguageInfoProvider;
    private readonly IPreferredLanguageRetriever preferredLanguageRetriever;
    private readonly IHttpRequestService httpRequestService;

    public LanguageDropdownViewComponent(
        IInfoProvider<ContentLanguageInfo> contentLanguageInfoProvider,
        IPreferredLanguageRetriever preferredLanguageRetriever,
        IHttpRequestService httpRequestService)
    {
        this.contentLanguageInfoProvider = contentLanguageInfoProvider;
        this.preferredLanguageRetriever = preferredLanguageRetriever;
        this.httpRequestService = httpRequestService;
    }

    /// <summary>
    /// Creates the language menu for the current page, or returns null when no page from the content tree serves the current request.
    /// </summary>
    public async Task<LanguageDropdownViewModel?> GetLanguageMenu()
    {
        var allLanguages = contentLanguageInfoProvider.Get().ToList();

        Dictionary<string, LanguageViewModel> languagesDictionary = [];

        foreach (var language in allLanguages)
        {
            string languageName = language.ContentLanguageName;
            string languageDisplayName = language.ContentLanguageDisplayName;
            string? url = await httpRequestService.GetCurrentPageUrlForLanguage(languageName);

            if (url is null)
            {
                return null;
            }

            languagesDictionary.Add(
                languageName,
                new LanguageViewModel() { DisplayName = languageDisplayName, CurrentPageUrl = url });
        }

        return new LanguageDropdownViewModel()
        {
            AvailableLanguages = languagesDictionary,
            SelectedLanguage = preferredLanguageRetriever.Get()
        };
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var model = await GetLanguageMenu();

        // Renders nothing on pages served by custom controller actions
        if (model is null)
        {
            return Content(string.Empty);
        }

        return View("~/Features/Languages/LanguageDropdown.cshtml", model);
    }
}
