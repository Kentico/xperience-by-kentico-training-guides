using Kentico.Content.Web.Mvc.Routing;
using Kentico.PageBuilder.Web.Mvc;
using Microsoft.AspNetCore.Mvc;
using TrainingGuides.Web.Features.Membership.Controllers;
using TrainingGuides.Web.Features.Membership.Widgets.ResetPassword;
using TrainingGuides.Web.Features.Shared.Helpers;

// NOTE: For an example of localizing widget name and description,
// see CallToActionWidgetViewComponent in Features/LandingPages/Widgets/CallToAction/

[assembly: RegisterWidget(
    identifier: ResetPasswordWidgetViewComponent.IDENTIFIER,
    viewComponentType: typeof(ResetPasswordWidgetViewComponent),
    name: "Reset password",
    propertiesType: typeof(ResetPasswordWidgetProperties),
    Description = "Allows members to request a reset password link.",
    IconClass = "icon-key")]

namespace TrainingGuides.Web.Features.Membership.Widgets.ResetPassword;

public class ResetPasswordWidgetViewComponent : ViewComponent
{
    private readonly IPreferredLanguageRetriever preferredLanguageRetriever;

    public const string IDENTIFIER = "TrainingGuides.ResetPasswordWidget";

    public ResetPasswordWidgetViewComponent(IPreferredLanguageRetriever preferredLanguageRetriever)
    {
        this.preferredLanguageRetriever = preferredLanguageRetriever;
    }

    public IViewComponentResult Invoke(ResetPasswordWidgetProperties properties)
    {
        var resetPasswordModel = BuildWidgetViewModel(properties);
        return View("~/Features/Membership/Widgets/ResetPassword/ResetPasswordWidget.cshtml", resetPasswordModel);
    }

    public ResetPasswordWidgetViewModel BuildWidgetViewModel(ResetPasswordWidgetProperties properties) =>
        new()
        {
            ActionUrl = GetActionUrl(),
            SubmitButtonText = properties.SubmitButtonText,
            EmailAddressLabel = properties.EmailAddressLabel
        };

    // The language route value fills the language segment of the action's route
    private string GetActionUrl() =>
        Url.Action(
            nameof(MemberManagementController.RequestPasswordReset),
            "MemberManagement",
            new RouteValueDictionary
            {
                [ApplicationConstants.LANGUAGE_KEY] = preferredLanguageRetriever.Get()
            })
        ?? string.Empty;

}
