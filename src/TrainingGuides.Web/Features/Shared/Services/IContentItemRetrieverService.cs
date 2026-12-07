using CMS.ContentEngine;
using Kentico.Content.Web.Mvc;
using TrainingGuides.Web.Features.Shared.OptionProviders.OrderBy;

namespace TrainingGuides.Web.Features.Shared.Services;

public interface IContentItemRetrieverService
{
    /// <summary>
    /// Retrieves the current page using ContentRetriever API
    /// </summary>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results. The default of 0 loads none.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns>The current web page content item of the specified type</returns>
    Task<T?> RetrieveCurrentPage<T>(
        int depth = 0,
        bool includeSecuredItems = true,
        string? languageName = null)
        where T : IWebPageFieldsSource, new();

    /// <summary>
    /// Retrieves Web page content item by ContentItemGuid using ContentRetriever API
    /// </summary>
    /// <param name="contentItemGuid">The content item GUID of the Web page content item.</param>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results. The default of 0 loads none.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns>A web page content item of the specified type, with the specified content item Guid</returns>
    Task<T?> RetrieveWebPageByContentItemGuid<T>(
        Guid contentItemGuid,
        int depth = 0,
        bool includeSecuredItems = true,
        string? languageName = null)
        where T : IWebPageFieldsSource, new();

    /// <summary>
    /// Retrieves child pages of a given web page using ContentRetriever API
    /// </summary>
    /// <param name="path">Path of the parent page</param>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results. The default of 0 loads none.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns>A collection of web pages that exist under the specified path in the content tree</returns>
    Task<IEnumerable<T>> RetrieveWebPageChildrenByPath<T>(
        string path,
        int depth = 0,
        bool includeSecuredItems = true,
        string? languageName = null)
        where T : IWebPageFieldsSource, new();

    /// <summary>
    /// Retrieves child pages of a given web page using ContentRetriever API with additional query configuration
    /// </summary>
    /// <param name="path">Path of the parent page</param>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="additionalQueryConfiguration">An action to configure additional query parameters</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns>A collection of web pages that exist under the specified path in the content tree</returns>
    Task<IEnumerable<T>> RetrieveWebPageChildrenByPath<T>(
        string path,
        int depth,
        bool includeSecuredItems,
        Action<RetrievePagesQueryParameters>? additionalQueryConfiguration,
        string? languageName = null)
        where T : IWebPageFieldsSource, new();

    /// <summary>
    /// Retrieves a web page content item by path without channel context using content item query API
    /// </summary>
    /// <typeparam name="T">Type of the web page to retrieve</typeparam>
    /// <param name="pathToMatch">Path where the web page lives</param>
    /// <param name="languageName">Name of the language</param>
    /// <param name="channelName">Name of the channel</param>
    /// <param name="forPreview">Indicates whether the retrieval is for preview (latest draft of items)</param>
    /// <param name="includeSecuredItems">Indicates whether to include secured items</param>
    /// <returns>The web page content item of the specified type</returns>
    Task<T?> RetrieveWebPageByPathWithoutContext<T>(
        string pathToMatch,
        string languageName,
        string channelName,
        bool forPreview,
        bool includeSecuredItems)
        where T : IWebPageFieldsSource, new();

    /// <summary>
    /// Retrieves child pages of a given web page without channel context using content item query API
    /// </summary>
    /// <param name="contentTypeNames">Content types of the child pages to retrieve</param>
    /// <param name="parentPagePath">Path of the parent page</param>
    /// <param name="customContentTypeQueryParameters">Type-level filtering through <see cref="ContentTypesQueryParameters"/></param>
    /// <param name="customContentQueryParameters">Query level filtering through <see cref="ContentQueryParameters"/></param>
    /// <param name="forPreview">Indicates whether the retrieval is for preview (latest draft of items)</param>
    /// <param name="includeSecuredItems">Indicates whether to include secured items</param>
    /// <param name="channelName">Name of the channel</param>
    /// <param name="depth">The maximum level of recursively linked content items to include in the results. The default of 0 loads none.</param>
    /// <param name="languageName">Name of the language. If null, all languages are retrieved.</param>
    /// <returns>A collection of web pages that exist under the specified path in the content tree</returns>
    Task<IEnumerable<IWebPageFieldsSource>> RetrieveWebPageChildrenByPathWithoutContext(
        IEnumerable<string> contentTypeNames,
        string parentPagePath,
        Func<ContentTypesQueryParameters, ContentTypesQueryParameters> customContentTypeQueryParameters,
        Func<ContentQueryParameters, ContentQueryParameters> customContentQueryParameters,
        bool forPreview,
        bool includeSecuredItems,
        string channelName,
        int depth = 0,
        string? languageName = null);

    /// <summary>
    /// Retrieves child pages of a given web page that are linked to specific content items, specified by list of reference IDs.
    /// </summary>
    /// <param name="parentPageContentTypeName">Content type of the parent page</param>
    /// <param name="parentPagePath">Path of the parent page</param>
    /// <param name="referenceFieldName">The page field name that contains the reference</param>
    /// <param name="referenceIds">Enumerable of IDs of content items</param>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results. The default of 0 loads none.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns>A collection of web pages which reference a given collection of content items</returns>
    Task<IEnumerable<T>> RetrieveWebPageChildrenByPathAndReference<T>(
        string parentPagePath,
        string referenceFieldName,
        IEnumerable<int> referenceIds,
        bool includeSecuredItems,
        int depth = 0,
        string? languageName = null)
        where T : IWebPageFieldsSource, new();

    /// <summary>
    /// Retrieves reusable content item by Guid using ContentRetriever API
    /// </summary>
    /// <param name="contentItemGuid">The GUID of the reusable content item.</param>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results. The default of 0 loads none.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns>A reusable content item of specified type, with the specified Guid</returns>
    Task<T?> RetrieveContentItemByGuid<T>(
        Guid contentItemGuid,
        int depth = 0,
        bool includeSecuredItems = true,
        string? languageName = null)
        where T : IContentItemFieldsSource, new();

    /// <summary>
    /// Retrieves reusable content items of specified type from specified smart folder.
    /// </summary>
    /// <param name="contentTypeName">Content type name of the content items the method should return</param>
    /// <param name="smartFolderGuid">GUID of the smart folder to retrieve the content items from</param>
    /// <param name="orderBy">Order the returned items ascending/descending</param>
    /// <param name="topN">Number of items to return</param>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results. The default of 0 loads none.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns>Enumerable collection of content items from the given smart folder</returns>
    Task<IEnumerable<T>> RetrieveReusableContentItemsFromSmartFolder<T>(
        Guid smartFolderGuid,
        OrderByOption orderBy,
        int topN,
        int depth = 0,
        bool includeSecuredItems = true,
        string? languageName = null)
        where T : IContentItemFieldsSource, new();

    /// <summary>
    /// Retrieves content items based on the provided schema name and tag guids.
    /// </summary>
    /// <param name="schemaName">The name of the reusable field schema</param>
    /// <param name="taxonomyColumnName">The name of the column that holds the taxonomy value</param>
    /// <param name="tagGuids">Guids of tags to filter the output by</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="includeContentTypeFields">Set to false when the query targets a reusable field schema and the caller does not use any content type fields. Only content item metadata and reusable field schema fields are returned, which skips mapping data the caller does not use.
    /// Do not combine false with a taxonomy filter such as WhereContainsTags unless the taxonomy column is null, rather than an empty string, on content types that do not use the schema. Without content type fields the query is flat, so the filter also evaluates those rows and SQL Server fails to parse the empty string as JSON.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns>An enumerable collection of content items that match the specified schema and tags</returns>
    Task<IEnumerable<IContentItemFieldsSource>> RetrieveContentItemsBySchemaAndTags(
        string schemaName,
        string taxonomyColumnName,
        IEnumerable<Guid> tagGuids,
        bool includeSecuredItems = true,
        bool includeContentTypeFields = true,
        string? languageName = null);

    /// <summary>
    /// Retrieves content items based on the provided list of schema names with additional query configuration.
    /// </summary>
    /// <typeparam name="T">The type of the content items to retrieve.</typeparam>
    /// <param name="schemaNames">The list of schema names to filter the content items.</param>
    /// <param name="additionalQueryConfiguration">An action to configure additional query parameters.</param>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results. The default of 0 loads none.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="includeContentTypeFields">Set to false when the query targets a reusable field schema and the caller does not use any content type fields. Only content item metadata and reusable field schema fields are returned, which skips mapping data the caller does not use.
    /// Do not combine false with a taxonomy filter such as WhereContainsTags unless the taxonomy column is null, rather than an empty string, on content types that do not use the schema. Without content type fields the query is flat, so the filter also evaluates those rows and SQL Server fails to parse the empty string as JSON.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns>An enumerable collection of content items that match the specified schemas and query configuration.</returns>
    Task<IEnumerable<T>> RetrieveContentItemsBySchemas<T>(
        IEnumerable<string> schemaNames,
        Action<RetrieveContentOfReusableSchemasQueryParameters> additionalQueryConfiguration,
        int depth = 0,
        bool includeSecuredItems = true,
        bool includeContentTypeFields = true,
        string? languageName = null);

    /// <summary>
    /// Retrieves items that reference a given set of item IDs through the provided field, filtered by the given schema name, with additional query configuration.
    /// </summary>
    /// <typeparam name="T">The type of the content items to retrieve.</typeparam>
    /// <param name="schemaName">The name of the schema to filter the parent items.</param>
    /// <param name="referenceFieldName">The name of the field that holds the reference to the child items.</param>
    /// <param name="referenceIds">The IDs of the referenced items to filter by.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results. The default of 0 loads none.</param>
    /// <param name="includeContentTypeFields">Set to false when the query targets a reusable field schema and the caller does not use any content type fields. Only content item metadata and reusable field schema fields are returned, which skips mapping data the caller does not use.
    /// Do not combine false with a taxonomy filter such as WhereContainsTags unless the taxonomy column is null, rather than an empty string, on content types that do not use the schema. Without content type fields the query is flat, so the filter also evaluates those rows and SQL Server fails to parse the empty string as JSON.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns>An enumerable collection of content items that reference the specified items.</returns>
    Task<IEnumerable<T>> RetrieveParentItemsOfSchema<T>(
        string schemaName,
        string referenceFieldName,
        IEnumerable<int> referenceIds,
        bool includeSecuredItems,
        int depth = 0,
        bool includeContentTypeFields = true,
        string? languageName = null);

    /// <summary>
    /// Retrieves a web page content item by path using ContentRetriever API
    /// </summary>
    /// <typeparam name="T">The type of the web page content item.</typeparam>
    /// <param name="pathToMatch">The Tree path of the web page item (can be found in the administration under the Properties tab).</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns>A web page content item of the specified type</returns>
    Task<T?> RetrieveWebPageByPath<T>(string pathToMatch,
        bool includeSecuredItems = true,
        string? languageName = null)
        where T : IWebPageFieldsSource, new();

    /// <summary>
    /// Retrieves a web page item by Id using the Content item query
    /// </summary>
    /// <param name="webPageItemId">The Id of the web page item</param>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results. The default of 0 loads none.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns><see cref="IWebPageFieldsSource"/> object containing generic <see cref="WebPageFields"/> for the item</returns>
    Task<IWebPageFieldsSource?> RetrieveWebPageById(
        int webPageItemId,
        int depth = 0,
        bool includeSecuredItems = true,
        string? languageName = null);

    /// <summary>
    /// Retrieves a web page item by Guid using the Content item query
    /// </summary>
    /// <param name="pageContentItemGuid">The GUID of the web page item</param>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results. The default of 0 loads none.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns><see cref="IWebPageFieldsSource"/> object containing generic <see cref="WebPageFields"/> for the item</returns>
    Task<IWebPageFieldsSource?> RetrieveWebPageByContentItemGuid(
        Guid pageContentItemGuid,
        int depth = 0,
        bool includeSecuredItems = true,
        string? languageName = null);

    /// <summary>
    /// Retrieves a web page item by Guid, with the content type-specific fields of the named
    /// content types included. Use this overload rather than the one above whenever the caller
    /// reads fields the page itself declares, such as its linked content item.
    /// </summary>
    /// <param name="pageContentItemGuid">The GUID of the web page item</param>
    /// <param name="contentTypeNames">The content types the page may be. Required: content type-specific
    /// fields cannot be selected by a query that has not been limited to specific content types.</param>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results. The default of 0 loads none.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns><see cref="IWebPageFieldsSource"/> object containing generic <see cref="WebPageFields"/> for the item</returns>
    Task<IWebPageFieldsSource?> RetrieveWebPageByContentItemGuid(
        Guid pageContentItemGuid,
        IEnumerable<string> contentTypeNames,
        int depth = 0,
        bool includeSecuredItems = true,
        string? languageName = null);

    /// <summary>
    /// Retrieves a web page item of any content type by Guid, with only the data needed to build its
    /// URL: no content type-specific fields and no linked items. Cached.
    /// </summary>
    /// <param name="pageContentItemGuid">The content item GUID of the web page item</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns><see cref="IWebPageFieldsSource"/> object for the page, or null if it does not exist</returns>
    Task<IWebPageFieldsSource?> RetrieveWebPageForUrlByContentItemGuid(
        Guid pageContentItemGuid,
        bool includeSecuredItems = true,
        string? languageName = null);

    /// <summary>
    /// Retrieves a reusable content item by Guid without knowing which of several content types it is.
    /// </summary>
    /// <param name="contentItemGuid">The GUID of the content item</param>
    /// <param name="contentTypeNames">The content types the item may be. Required: content type-specific
    /// fields cannot be selected by a query that has not been limited to specific content types.</param>
    /// <param name="depth">The maximum level of recursively linked content items that should be included in the results. The default of 0 loads none.</param>
    /// <param name="includeSecuredItems">If true, secured items will be included in the results.</param>
    /// <param name="languageName">The language to query. If null, the language will be inferred from the URL of the current request.</param>
    /// <returns><see cref="IContentItemFieldsSource"/> object for the item, or null if it does not exist</returns>
    Task<IContentItemFieldsSource?> RetrieveContentItemByGuid(
        Guid contentItemGuid,
        IEnumerable<string> contentTypeNames,
        int depth = 0,
        bool includeSecuredItems = true,
        string? languageName = null);

}
