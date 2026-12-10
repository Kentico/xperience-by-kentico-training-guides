using Kentico.Xperience.Mjml.StarterKit.Rcl.Mapping;
using Kentico.Xperience.Mjml.StarterKit.Rcl.Widgets;
using TrainingGuides.Web.Features.Articles.EmailWidgets;
using TrainingGuides.Web.Features.Articles.Services;
using TrainingGuides.Web.Features.DataProtection.Services;
using TrainingGuides.Web.Features.EmailNotifications;
using TrainingGuides.Web.Features.Html.Services;
using TrainingGuides.Web.Features.Membership.Profile;
using TrainingGuides.Web.Features.Membership.Services;
using TrainingGuides.Web.Features.Newsletters.NatureSpotlight;
using TrainingGuides.Web.Features.FinancialServices.Services;
using TrainingGuides.Web.Features.SEO;
using TrainingGuides.Web.Features.Shared.EmailBuilder;
using TrainingGuides.Web.Features.Shared.EmailBuilder.Mappers;
using TrainingGuides.Web.Features.Shared.Services;
using TrainingGuides.Web.Features.Shared.OptionProviders;
using TrainingGuides.Web.OneTimeCode;
using TrainingGuides.Web.Features.ContactImport;
using TrainingGuides.Web.Commerce.Products.Services;
using TrainingGuides.Web.Features.Commerce.Products.Services;
using TrainingGuides.Web.Features.LeadScoring.Services;
using CMS.Commerce;

namespace TrainingGuides.Web;

public static class ServiceCollectionExtensions
{
    public static void AddTrainingGuidesServices(this IServiceCollection services)
    {
        services.AddSingleton<IContentTypeService, ContentTypeService>();
        services.AddSingleton<IStringEncryptionService, AesEncryptionService>();
        services.AddSingleton<IFormCollectionService, FormCollectionService>();
        services.AddSingleton<ICookieConsentService, CookieConsentService>();
        services.AddSingleton<IContentItemRetrieverService, ContentItemRetrieverService>();
        services.AddSingleton<IHttpRequestService, HttpRequestService>();
        services.AddSingleton<IServicePageService, ServicePageService>();
        services.AddSingleton<IComponentStyleEnumService, ComponentStyleEnumService>();
        services.AddSingleton<IEmailNotificationService, EmailNotificationService>();
        services.AddSingleton<IMemberContactService, MemberContactService>();
        services.AddSingleton<IUpdateProfileService, UpdateProfileService>();
        services.AddSingleton<ICountryService, CountryService>();
        services.AddSingleton<IEnumStringService, EnumStringService>();
        services.AddSingleton<IContactImportService, ContactishContactImportService>();
        services.AddSingleton<ILeadScoreCalculator, LeadScoreCalculator>();
        services.AddSingleton<ILeadScoringService, LeadScoringService>();


        services.AddScoped<IArticlePageService, ArticlePageService>();
        services.AddScoped<IMembershipService, MembershipService>();
        services.AddScoped<IGuidesRoleService, GuidesRoleService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IHeadTagStoreService, HeadTagStoreService>();
        services.AddScoped<IComponentModelMapper<ImageWidgetModel>, ImageEmailWidgetModelMapper>();
        services.AddScoped<IComponentModelMapper<ProductWidgetModel>, ProductEmailWidgetModelMapper>();
        services.AddScoped<IComponentModelMapper<ArticleEmailWidgetModel>, ArticleEmailWidgetModelMapper>();
        services.AddScoped<INatureSpotlightEmailService, NatureSpotlightEmailService>();
        services.AddScoped<IEmailDataMapper, TrainingGuidesEmailDataMapper>();

        services.AddTransient<IContentItemRetrieverService, ContentItemRetrieverService>();
        services.AddTransient(typeof(IProductDataRetriever<,>), typeof(TrainingGuidesProductDataRetriever<,>));
        // Since the ArticleConverter is one-time code, meant to be deleted after its first use, we won't bother with an interface.
        services.AddTransient<ArticleConverter>();

    }

    public static void AddTrainingGuidesOptions(this IServiceCollection services)
    {
        services.ConfigureOptions<EmailNotificationOptionsSetup>();
        services.ConfigureOptions<RobotsOptionsSetup>();
        services.Configure<TrainingGuidesEmailBuilderOptions>(options =>
        {
            options.AllowedArticleContentTypes = [ArticlePage.CONTENT_TYPE_NAME];
            options.AllowedGeneralEmailTemplateContentTypes = [BasicEmail.CONTENT_TYPE_NAME];
        });
    }
}
