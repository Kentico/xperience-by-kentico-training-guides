using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Kentico.PageBuilder.Web.Mvc;
using TrainingGuides.Web.Features.Shared.OptionProviders.OrderBy;
using TrainingGuides.Web.Features.Shared.Services;
using TrainingGuides.Web.Features.Gallery.Widgets.GalleryWidget;
using TrainingGuides.Web.Features.Shared.Models;

// NOTE: For an example of localizing widget name and description,
// see CallToActionWidgetViewComponent in Features/LandingPages/Widgets/CallToAction/

[assembly:
    RegisterWidget(GalleryWidgetViewComponent.IDENTIFIER, typeof(GalleryWidgetViewComponent), "Gallery widget",
        typeof(GalleryWidgetProperties), Description = "Displays gallery of images from a smart folder", IconClass = "icon-pictures")]

namespace TrainingGuides.Web.Features.Gallery.Widgets.GalleryWidget;

public class GalleryWidgetViewComponent : ViewComponent
{
    public const string IDENTIFIER = "TrainingGuides.GalleryWidget";

    private readonly IContentItemRetrieverService contentItemRetrieverService;

    public GalleryWidgetViewComponent(IContentItemRetrieverService contentItemRetrieverService)
    {
        this.contentItemRetrieverService = contentItemRetrieverService;
    }

    public async Task<ViewViewComponentResult> InvokeAsync(GalleryWidgetProperties properties)
    {
        var model = new GalleryWidgetViewModel
        {
            Title = properties.Title
        };

        var smartFolderGuid = properties.SmartFolder?.Identifier ?? Guid.Empty;
        var orderBy = properties.OrderBy.Equals(OrderByOption.OldestFirst.ToString())
            ? OrderByOption.OldestFirst
            : OrderByOption.NewestFirst;
        int topN = properties.TopN;

        if (!smartFolderGuid.Equals(Guid.Empty))
        {
            var galleryImages = await RetrieveGalleryImages(smartFolderGuid, orderBy, topN);
            model.Images = galleryImages.Select(GetGalleryImageViewModel).ToList();
        }

        return View("~/Features/Gallery/Widgets/GalleryWidget/GalleryWidget.cshtml", model);
    }

    private async Task<IEnumerable<GalleryImage>> RetrieveGalleryImages(Guid smartFolderGuid, OrderByOption orderBy, int topN) =>
        await contentItemRetrieverService.RetrieveReusableContentItemsFromSmartFolder<GalleryImage>(
            smartFolderGuid,
            orderBy,
            topN,
            depth: 1);

    private AssetViewModel GetGalleryImageViewModel(GalleryImage galleryImage) =>
        AssetViewModel.GetViewModel(galleryImage.GalleryImageAsset.FirstOrDefault());
}
