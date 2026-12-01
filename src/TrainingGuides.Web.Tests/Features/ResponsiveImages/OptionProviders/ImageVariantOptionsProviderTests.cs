using CMS.ContentEngine;
using Kentico.Xperience.Admin.Base.FormAnnotations;
using TrainingGuides.Web.Features.ResponsiveImages.OptionProviders;
using Xunit;

namespace TrainingGuides.Web.Tests.Features.ResponsiveImages.OptionProviders;

public class ImageVariantOptionsProviderTests
{
    private static ImageVariantOptionsProvider.VariantDefinition SmartCrop(string codeName,
        string displayName, int width, int height) =>
        new(codeName, displayName, width, height, MediaTransformationType.SmartCrop);

    private static ImageVariantOptionsProvider.VariantDefinition Scaled(string codeName,
        string displayName, int width, int height) =>
        new(codeName, displayName, width, height, MediaTransformationType.Scale);

    private static List<DropDownOptionItem> Build(
        params ImageVariantOptionsProvider.VariantDefinition[] definitions) =>
        ImageVariantOptionsProvider.BuildOptionItems(definitions).ToList();

    [Fact]
    public void BuildOptionItems_ListsNoOptions_WhenThereAreNoDefinitions()
    {
        // Act
        var options = Build();

        // Assert
        Assert.Empty(options);
    }

    [Fact]
    public void BuildOptionItems_LeavesOutScaledDefinitions()
    {
        // Arrange
        var definitions = new[]
        {
            Scaled("ScaleW480", "Responsive XS", 480, 0),
            SmartCrop("Card800x600", "Card 4:3", 800, 600),
            Scaled("Box1200x800", "Bounding box", 1200, 800)
        };

        // Act
        var options = Build(definitions);

        // Assert
        var option = Assert.Single(options);
        Assert.Equal("Card800x600", option.Value);
    }

    [Fact]
    public void BuildOptionItems_OrdersSmartCropsByWidthThenHeight()
    {
        // Arrange
        var definitions = new[]
        {
            SmartCrop("HeroWide1920x1080", "Hero, wide screens", 1920, 1080),
            SmartCrop("Card800x600", "Card 4:3", 800, 600),
            SmartCrop("Card800x450", "Card 16:9", 800, 450),
            SmartCrop("Thumbnail256x256", "Thumbnail", 256, 256)
        };

        // Act
        var options = Build(definitions);

        // Assert
        Assert.Equal(
            ["Thumbnail256x256", "Card800x450", "Card800x600", "HeroWide1920x1080"],
            options.Select(option => option.Value));
    }

    [Fact]
    public void BuildOptionItems_CaptionsDisplayNameWithDimensions()
    {
        // Arrange
        var definition = SmartCrop("Card800x600", "Card 4:3", 800, 600);

        // Act
        var options = Build(definition);

        // Assert
        Assert.Equal("Card 4:3 (800 × 600 px)", Assert.Single(options).Text);
    }
}
