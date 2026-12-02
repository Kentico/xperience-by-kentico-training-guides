using AspNetCore.Unobtrusive.Ajax;
using CMS.EmailEngine;
using Kentico.Activities.Web.Mvc;
using Kentico.Content.Web.Mvc.Routing;
using Kentico.EmailBuilder.Web.Mvc;
using Kentico.Membership;
using Kentico.OnlineMarketing.Web.Mvc;

// using Kentico.CrossSiteTracking.Web.Mvc;
// using Kentico.OnlineMarketing.Web.Mvc;
using Kentico.PageBuilder.Web.Mvc;
using Kentico.Web.Mvc;
using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.ManagementApi;
using Kentico.Xperience.Mjml;
using Kentico.Xperience.Mjml.StarterKit.Rcl;
using Microsoft.AspNetCore.Identity;
using TrainingGuides;
using TrainingGuides.Web;
using TrainingGuides.Web.Features.DataProtection.Shared;
using TrainingGuides.Web.Features.Membership;
using TrainingGuides.Web.Features.Shared.Helpers;
using TrainingGuides.Admin.Localization;
using TrainingGuides.Admin;
//using TrainingGuides.Web.Features.Shared.Helpers.Startup;

// Functionality related to cross-site tracking is currently disabled while we investigate an issue (#85 on GitHub)
// string trainingGuidesAllowSpecificOrigins = "_trainingGuidesAllowSpecificOrigins";

var builder = WebApplication.CreateBuilder(args);

// Functionality related to cross-site tracking is currently disabled while we investigate an issue (#85 on GitHub)
// builder.Services.AddCors(options =>
// {
//     options.AddPolicy(name: trainingGuidesAllowSpecificOrigins,
//         policy =>
//         {
//             policy
//             .WithOrigins("https://The-URL-of-your-external-site.com")
//             .WithHeaders("content-type")
//             .AllowAnyMethod()
//             .AllowCredentials();
//         });
// });

// Enable desired Kentico Xperience features
builder.Services
    .AddKentico(async features =>
    {
        features.UsePageBuilder(new PageBuilderOptions
        {
            DefaultSectionIdentifier = ComponentIdentifiers.Sections.SINGLE_COLUMN,
            RegisterDefaultSection = false,
            ContentTypeNames = new[] {
                LandingPage.CONTENT_TYPE_NAME,
                ArticlePage.CONTENT_TYPE_NAME,
                DownloadsPage.CONTENT_TYPE_NAME,
                EmptyPage.CONTENT_TYPE_NAME,
                ServicePage.CONTENT_TYPE_NAME,
                ProfilePage.CONTENT_TYPE_NAME,
                ProductPage.CONTENT_TYPE_NAME,
                StoreSection.CONTENT_TYPE_NAME
            }
        });
        // Functionality related to cross-site tracking is currently disabled while we investigate an issue (#85 on GitHub)
        // features.UseCrossSiteTracking(
        //     new CrossSiteTrackingOptions
        //     {
        //         ConsentSettings = new[] {
        //             new CrossSiteTrackingConsentOptions
        //             {
        //                 WebsiteChannelName = "TrainingGuidesPages",
        //                 ConsentName = await StartupHelper.GetMarketingConsentCodeName(),
        //                 AgreeCookieLevel = CookieLevel.All.Level
        //             }
        //         },
        //     });
        features.UseActivityTracking();
        features.UseWebPageRouting(new WebPageRoutingOptions { LanguageNameRouteValuesKey = ApplicationConstants.LANGUAGE_KEY });
        features.UseEmailMarketing();
        features.UseEmailBuilder();
    })
    // Must happen AFTER AddKentico to ensure that the Kentico localization services are registered
    .Configure<AdminLocalizationOptions>(options =>
    {
        options.DefaultCultureCode = LocalizationConstants.EnglishUSCultureCode;
        options.SupportedCultures =
        [
            new AdminCulture
            {
                CultureCode = LocalizationConstants.EnglishUSCultureCode,
                DisplayName = LocalizationConstants.EnglishUSDisplayName,
                UseDefaultSystemUICulture = true
            },
            new AdminCulture
            {
                CultureCode = LocalizationConstants.SpanishMXCultureCode,
                DisplayName = LocalizationConstants.SpanishMXDisplayName,
            },
            new AdminCulture
            {
                CultureCode = LocalizationConstants.FrenchCultureCode,
                DisplayName = LocalizationConstants.FrenchDisplayName,
            }
        ];
    });

builder.Services.Configure<SystemEmailOptions>(options =>
{
    options.ServiceDomain = builder.Configuration["SystemEmailOptions:ServiceDomain"];
});

builder.Services.AddXperienceSmtp(options =>
{
    options.Server = new SmtpServer { Host = "localhost", Port = 25 };
});

builder.Services.Configure<EmailBuilderOptions>(options =>
{
    // Allows Email Builder for the provided content types
    options.AllowedEmailContentTypeNames = [BasicEmail.CONTENT_TYPE_NAME, NatureSpotlightEmail.CONTENT_TYPE_NAME];
    // Replaces the default Email Builder section
    options.RegisterDefaultSection = false;
    options.DefaultSectionIdentifier = ComponentIdentifiers.EmailBuilderSections.GENERAL;
});

builder.Services.AddMjmlForEmails();

// Configure the Starter Kit options
builder.Services.AddKenticoMjmlStarterKit(options =>
{
    options.StyleSheetPath = "EmailBuilder.css";
    options.AllowedImageContentTypes = [Asset.CONTENT_TYPE_NAME];
    options.AllowedProductContentTypes = [ServicePage.CONTENT_TYPE_NAME];
});

builder.Services.Configure<CookieLevelOptions>(options =>
{
    options.CookieConfigurations.Add(CookieNames.COOKIE_CONSENT_LEVEL, CookieLevel.System);
    options.CookieConfigurations.Add(CookieNames.COOKIE_ACCEPTANCE, CookieLevel.System);
    options.CookieConfigurations.Add(CookieNames.COOKIE_AUTHENTICATION, CookieLevel.Essential);
});

builder.Services
    .AddIdentity<GuidesMember, GuidesRole>(options =>
    {
        options.SignIn.RequireConfirmedEmail = true;
        options.User.RequireUniqueEmail = true;
    })
    .AddUserStore<ApplicationUserStore<GuidesMember>>()
    .AddRoleStore<ApplicationRoleStore<GuidesRole>>()
    .AddUserManager<UserManager<GuidesMember>>()
    .AddRoleManager<RoleManager<GuidesRole>>()
    .AddSignInManager<SignInManager<GuidesMember>>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = new PathString(ApplicationConstants.EXPECTED_SIGN_IN_PATH);
    options.AccessDeniedPath = new PathString(ApplicationConstants.ACCESS_DENIED_ACTION_PATH);
    options.ReturnUrlParameter = ApplicationConstants.RETURN_URL_PARAMETER;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = CookieNames.COOKIE_AUTHENTICATION;
});

builder.Services.AddAuthorization();

builder.Services.AddAuthentication();

// Management API - powers the Xperience Management MCP server.
// Local development only: it provides basic authentication and no per-operation authorization,
// so it must never be enabled for production or any publicly reachable instance.
// Opt in by supplying a secret of at least 32 characters, either as the "ManagementApiSecret"
// configuration value (user secrets are already set up for this project) or as the
// MANAGEMENT_API_SECRET environment variable, which is also what the MCP server reads.
// Registered after the authentication and authorization services it builds on.
string? managementApiSecret = builder.Environment.IsDevelopment()
    ? builder.Configuration["ManagementApiSecret"] ?? builder.Configuration["MANAGEMENT_API_SECRET"]
    : null;

bool managementApiEnabled = !string.IsNullOrWhiteSpace(managementApiSecret);

if (managementApiEnabled)
{
    builder.Services.AddKenticoManagementApi(options => options.Secret = managementApiSecret!);
}

builder.Services.AddUnobtrusiveAjax();

builder.Services.AddTrainingGuidesServices();
builder.Services.AddTrainingGuidesOptions();
builder.Services.AddTrainingGuidesAdminServices();

builder.Services.AddControllersWithViews(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

builder.Services.AddMvc()
    .AddMvcLocalization()
    .AddDataAnnotationsLocalization(options =>
    {
        options.DataAnnotationLocalizerProvider = (type, factory) =>
            factory.Create(typeof(TrainingGuides.Web.SharedResources));
    });

builder.Services.AddDistributedMemoryCache();

var app = builder.Build();

app.InitKentico();
app.UseStaticFiles();

app.UseCookiePolicy();
app.UseAuthentication();

if (managementApiEnabled)
{
    app.UseKenticoManagementApi();
}

app.UseKentico();
app.UseAuthorization();

app.Kentico().MapRoutes();

// Functionality related to cross-site tracking is currently disabled while we investigate an issue (#85 on GitHub)
// app.UseCors(trainingGuidesAllowSpecificOrigins);

app.Run();
