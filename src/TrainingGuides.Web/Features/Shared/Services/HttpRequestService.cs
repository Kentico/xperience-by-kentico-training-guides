using CMS.Websites.Routing;
using Kentico.Content.Web.Mvc;

namespace TrainingGuides.Web.Features.Shared.Services;

public class HttpRequestService(
    IHttpContextAccessor httpContextAccessor,
    IWebPageDataContextRetriever webPageDataContextRetriever,
    IWebPageUrlRetriever webPageUrlRetriever,
    IWebsiteChannelContext websiteChannelContext) : IHttpRequestService
{
    private string GetBaseUrl(HttpRequest currentRequest)
    {
        var url = new UriBuilder()
        {
            Scheme = currentRequest.Scheme,
            Host = currentRequest.Host.Host,
            Path = currentRequest.PathBase,
            Port = currentRequest.Host.Port ?? 80
        };

        return url.ToString().TrimEnd('/');
    }

    private HttpRequest RetrieveCurrentRequest() => httpContextAccessor?.HttpContext?.Request
            ?? throw new NullReferenceException("Unable to retrieve current request context.");

    /// <inheritdoc/>
    public string GetBaseUrl()
    {
        var currentRequest = RetrieveCurrentRequest();
        return GetBaseUrl(currentRequest);
    }

    /// <inheritdoc/>
    public async Task<string?> GetCurrentPageUrlForLanguage(string languageName)
    {
        // Requests served by custom controller actions have no page data context.
        if (!webPageDataContextRetriever.TryRetrieve(out var currentPage))
        {
            return null;
        }

        // In preview, gets the latest URL, so pages that aren't published yet have a URL too.
        var url = await webPageUrlRetriever.Retrieve(
            currentPage.WebPage.WebPageItemID,
            languageName,
            forPreview: websiteChannelContext.IsPreview);

        return url.AbsoluteUrl;
    }

    /// <inheritdoc/>
    public async Task<string> GetPageRelativeUrl(Guid webpageGuid, string language)
    {
        var url = await webPageUrlRetriever.Retrieve(webpageGuid, language);
        return url.RelativePath;
    }

    /// <inheritdoc/>
    public string GetQueryStringValue(string parameter) => httpContextAccessor.HttpContext?.Request.Query[parameter].ToString() ?? string.Empty;

    /// <inheritdoc/>
    public string ExtractRelativePath(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return string.Empty;
        }

        var uri = new Uri(url, UriKind.RelativeOrAbsolute);

        return uri.IsAbsoluteUri
            ? uri.PathAndQuery
            : uri.OriginalString;
    }
}
