using CMS.ContentEngine;
using Kentico.PageBuilder.Web.Mvc;
using Kentico.Xperience.Admin.Base.FormAnnotations;
using TrainingGuides.Web.Features.ResponsiveImages.OptionProviders;

namespace TrainingGuides.Web.Features.ResponsiveImages.Widgets.ImageWidget;

/// <summary>
/// Configuration properties for the "Image" widget.
/// </summary>
public class ImageWidgetProperties : IWidgetProperties
{
    /// <summary>
    /// <see cref="SizeMode"/> value that renders the responsive width series.
    /// </summary>
    public const string RESPONSIVE = "responsive";

    /// <summary>
    /// <see cref="SizeMode"/> value that renders the variant in <see cref="ImageVariant"/>.
    /// </summary>
    public const string FIXED = "fixed";

    private const string RESPONSIVE_LABEL = "Responsive";
    private const string FIXED_LABEL = "Fixed variant";

    private const string SIZE_MODE_OPTIONS =
        $"{RESPONSIVE};{RESPONSIVE_LABEL}\n{FIXED};{FIXED_LABEL}";

    private const string SIZE_MODE_EXPLANATION = $"""
        <strong>{RESPONSIVE_LABEL}</strong>: automatically selects the most suitable variant.<br>
        <strong>{FIXED_LABEL}</strong>: selects a variant with fixed size. The variant can change the image's aspect ratio.
        """;

    /// <summary>
    /// Reference to the selected Asset content item.
    /// </summary>
    [ContentItemSelectorComponent(Asset.CONTENT_TYPE_NAME,
        Label = "Image", MaximumItems = 1, Order = 10)]
    public IEnumerable<ContentItemReference> Image { get; set; } = [];

    /// <summary>
    /// Whether the image adapts to the screen (<see cref="RESPONSIVE"/>) or renders the
    /// <see cref="ImageVariant"/> on every screen (<see cref="FIXED"/>).
    /// </summary>
    [RadioGroupComponent(Label = "Image size",
        Options = SIZE_MODE_OPTIONS,
        ExplanationText = SIZE_MODE_EXPLANATION,
        ExplanationTextAsHtml = true,
        Order = 20)]
    public string SizeMode { get; set; } = RESPONSIVE;

    /// <summary>
    /// Code name of the Smart crop variant rendered when <see cref="SizeMode"/> is
    /// <see cref="FIXED"/>. Ignored in <see cref="RESPONSIVE"/> mode.
    /// </summary>
    [DropDownComponent(Label = "Variant",
        DataProviderType = typeof(ImageVariantOptionsProvider),
        Placeholder = "Select a variant",
        ExplanationText = "An image that lacks the selected variant shows as responsive.",
        Order = 30)]
    [VisibleIfEqualTo(nameof(SizeMode), FIXED, StringComparison.OrdinalIgnoreCase)]
    public string? ImageVariant { get; set; }
}
