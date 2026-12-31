namespace TrainingGuides.Web.Features.Shared.Services;

public interface IHttpRequestService
{
    /// <summary>
    /// Retrieves Base URL from the current request context.
    /// </summary>
    /// <returns>The base URL. If current request contains language, it will NOT be returned with the base URL.</returns>
    /// <exception cref="NullReferenceException">Thrown when unable to retrieve current request context.</exception>
    string GetBaseUrl();

    /// <summary>
    /// Retrieves the absolute URL of the currently displayed page in the specified language.
    /// </summary>
    /// <param name="languageName">Language code name (e.g., "es" for Spanish, "en" for English)</param>
    /// <returns>The absolute URL of the page (e.g., http://localhost:1234/es/cookie-policy), or null when no page from the content tree serves the current request.</returns>
    Task<string?> GetCurrentPageUrlForLanguage(string languageName);

    /// <summary>
    /// Retrieves URL of the specified page for a specific language
    /// </summary>
    /// <param name="webpageGuid">GUID of the webpage to retrieve a URL of.</param>
    /// <param name="language">Two-letter language code (e.g., "es" for Spanish, "en" for English)</param>
    /// <returns>Language specific URL of the current page (e.g. website.com/es/page)</returns>
    Task<string> GetPageRelativeUrl(Guid webpageGuid, string language);

    /// <summary>
    /// Retrieves the value of the specified query string parameter
    /// </summary>
    /// <param name="parameter">The name of the query string parameter to retrieve</param>
    /// <returns>The value of the specified query string parameter</returns>
    string GetQueryStringValue(string parameter);

    /// <summary>
    /// Extracts the relative path from the specified URL.
    /// </summary>
    /// <param name="url">The URL to extract the relative path from.</param>
    string ExtractRelativePath(string url);
}
