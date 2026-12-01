using CMS.ContentEngine;
using CMS.DataEngine;
using Kentico.Xperience.Admin.Base.FormAnnotations;

namespace TrainingGuides.Web.Features.ResponsiveImages.OptionProviders;

/// <summary>
/// Populates a drop-down with the Smart crop image variant definitions.
/// </summary>
/// <param name="standardMediaDimensionsInfoProvider">
/// Provider used to query image variant definitions.
/// </param>
public class ImageVariantOptionsProvider(
    IInfoProvider<StandardMediaDimensionsInfo> standardMediaDimensionsInfoProvider)
    : IDropDownOptionsProvider
{
    /// <inheritdoc/>
    public async Task<IEnumerable<DropDownOptionItem>> GetOptionItems()
    {
        var definitions = await standardMediaDimensionsInfoProvider.Get()
            .GetEnumerableTypedResultAsync();

        return BuildOptionItems(definitions.Select(definition => new VariantDefinition(
            definition.StandardMediaDimensionsName,
            definition.StandardMediaDimensionsDisplayName,
            definition.StandardMediaDimensionsWidth,
            definition.StandardMediaDimensionsHeight,
            definition.StandardMediaDimensionsTransformationType)));
    }

    /// <summary>
    /// Selects available Smart crop definitions.
    /// </summary>
    /// <param name="definitions">The image variant definitions to format.</param>
    /// <returns>Drop-down options with variant code names as values.</returns>
    internal static IEnumerable<DropDownOptionItem> BuildOptionItems(
        IEnumerable<VariantDefinition> definitions) =>
        definitions
            .Where(definition => definition.TransformationType == MediaTransformationType.SmartCrop)
            .OrderBy(definition => definition.Width)
            .ThenBy(definition => definition.Height)
            .Select(definition => new DropDownOptionItem
            {
                Value = definition.CodeName,
                Text = $"{definition.DisplayName} ({definition.Width} × {definition.Height} px)"
            });

    /// <summary>
    /// Stores available configuration options.
    /// </summary>
    /// <param name="CodeName">The definition's code name, used as the option value.</param>
    /// <param name="DisplayName">The definition's display name.</param>
    /// <param name="Width">Width in pixels.</param>
    /// <param name="Height">Height in pixels.</param>
    /// <param name="TransformationType">The variant transformation type.</param>
    internal record VariantDefinition(string CodeName, string DisplayName, int Width,
        int Height, MediaTransformationType TransformationType);
}
