using Kentico.Content.Web.Mvc.Routing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Moq;
using TrainingGuides.Web.Features.Membership.Services;
using TrainingGuides.Web.Features.Membership.Widgets.SignIn;
using TrainingGuides.Web.Features.Shared.Helpers;
using TrainingGuides.Web.Features.Shared.Services;
using Xunit;

namespace TrainingGuides.Web.Tests.Features.Membership.Widgets.SignIn;

public class SignInWidgetViewComponentTests
{
    private readonly SignInWidgetViewComponent viewComponent;
    private readonly Mock<IHttpRequestService> httpRequestServiceMock;
    private readonly Mock<IPreferredLanguageRetriever> preferredLanguageRetrieverMock;
    private readonly Mock<IMembershipService> membershipServiceMock;
    private readonly Mock<IUrlHelper> urlHelperMock;

    private const string ACTION_URL = $"/en{ApplicationConstants.AUTHENTICATE_ACTION_PATH}";
    private const string SIGN_IN = "Sign In";
    private const string SUBMIT = "Submit";
    private const string USERNAME = "Username";
    private const string PASSWORD = "Password";
    private const string STAY_SIGNED_IN = "Stay Signed In";

    private readonly SignInWidgetProperties referenceProperties;

    public SignInWidgetViewComponentTests()
    {
        httpRequestServiceMock = new Mock<IHttpRequestService>();
        httpRequestServiceMock.Setup(x => x.GetQueryStringValue(It.IsAny<string>())).Returns(string.Empty);

        preferredLanguageRetrieverMock = new Mock<IPreferredLanguageRetriever>();
        preferredLanguageRetrieverMock.Setup(x => x.Get()).Returns("en");

        membershipServiceMock = new Mock<IMembershipService>();
        membershipServiceMock.Setup(x => x.IsMemberAuthenticated()).ReturnsAsync(true);

        urlHelperMock = new Mock<IUrlHelper>();
        urlHelperMock.Setup(x => x.Action(It.IsAny<UrlActionContext>())).Returns(BuildActionUrl);

        viewComponent = new SignInWidgetViewComponent(
            httpRequestServiceMock.Object,
            preferredLanguageRetrieverMock.Object,
            membershipServiceMock.Object)
        {
            Url = urlHelperMock.Object
        };

        referenceProperties = new SignInWidgetProperties()
        {
            FormTitle = SIGN_IN,
            SubmitButtonText = SUBMIT,
            UserNameLabel = USERNAME,
            PasswordLabel = PASSWORD,
            StaySignedInLabel = STAY_SIGNED_IN
        };
    }

    private static string BuildActionUrl(UrlActionContext context)
    {
        var values = new RouteValueDictionary(context.Values);
        string url = $"/{values[ApplicationConstants.LANGUAGE_KEY]}/{context.Controller}/{context.Action}";

        return values.TryGetValue(ApplicationConstants.RETURN_URL_PARAMETER, out object? returnUrl)
            ? $"{url}?{ApplicationConstants.RETURN_URL_PARAMETER}={returnUrl}"
            : url;
    }

    [Fact]
    public async Task BuildWidgetViewModel_SetsActionUrl_ToAuthenticateAction_InPreferredLanguage()
    {
        var viewModel = await viewComponent.BuildWidgetViewModel(referenceProperties);
        Assert.Equal(ACTION_URL, viewModel.ActionUrl);
    }

    [Fact]
    public async Task BuildWidgetViewModel_WhenQueryStringHasRelativeReturnUrl_AddsReturnUrl_ToActionUrl()
    {
        httpRequestServiceMock.Setup(x => x.GetQueryStringValue(ApplicationConstants.RETURN_URL_PARAMETER)).Returns("/en/articles");

        var viewModel = await viewComponent.BuildWidgetViewModel(referenceProperties);
        Assert.Equal($"{ACTION_URL}?{ApplicationConstants.RETURN_URL_PARAMETER}=/en/articles", viewModel.ActionUrl);
    }

    [Fact]
    public async Task BuildWidgetViewModel_WhenQueryStringHasAbsoluteReturnUrl_DoesNOTAddReturnUrl_ToActionUrl()
    {
        httpRequestServiceMock.Setup(x => x.GetQueryStringValue(ApplicationConstants.RETURN_URL_PARAMETER)).Returns("https://example.com/articles");

        var viewModel = await viewComponent.BuildWidgetViewModel(referenceProperties);
        Assert.Equal(ACTION_URL, viewModel.ActionUrl);
    }

    [Fact]
    public async Task BuildWidgetViewModel_WhenUserSetsRedirectPage_SetsDefaultRedirectPageGuid_ToWebPageGuid()
    {
        var testGuid = Guid.NewGuid();
        referenceProperties.DefaultRedirectPage = [new() { Identifier = testGuid }];

        var viewModel = await viewComponent.BuildWidgetViewModel(referenceProperties);
        Assert.Equal(testGuid, viewModel.DefaultRedirectPageGuid);
    }

    [Fact]
    public async Task BuildWidgetViewModel_WhenUserDoesNOTSetRedirectPage_SetsDefaultRedirectPageGuid_ToEmptyGuid()
    {
        var viewModel = await viewComponent.BuildWidgetViewModel(referenceProperties);
        Assert.Equal(Guid.Empty, viewModel.DefaultRedirectPageGuid);
    }

    [Fact]
    public async Task BuildWidgetViewModel_WhenUserIsAuthenticated_SetsDisplayForm_ToFalse()
    {
        membershipServiceMock.Setup(x => x.IsMemberAuthenticated()).ReturnsAsync(true);

        var viewModel = await viewComponent.BuildWidgetViewModel(referenceProperties);
        Assert.False(viewModel.DisplayForm);
    }

    [Fact]
    public async Task BuildWidgetViewModel_WhenUserIsNOTAuthenticated_SetsDisplayForm_ToTrue()
    {
        membershipServiceMock.Setup(x => x.IsMemberAuthenticated()).ReturnsAsync(false);

        var viewModel = await viewComponent.BuildWidgetViewModel(referenceProperties);
        Assert.True(viewModel.DisplayForm);
    }

    [Fact]
    public async Task BuildWidgetViewModel_SetsFormLabels_BasedOnWidgetProperties()
    {
        var viewModel = await viewComponent.BuildWidgetViewModel(referenceProperties);
        Assert.Equal(referenceProperties.FormTitle, viewModel.FormTitle);
        Assert.Equal(referenceProperties.SubmitButtonText, viewModel.SubmitButtonText);
        Assert.Equal(referenceProperties.UserNameLabel, viewModel.UserNameOrEmailLabel);
        Assert.Equal(referenceProperties.PasswordLabel, viewModel.PasswordLabel);
        Assert.Equal(referenceProperties.StaySignedInLabel, viewModel.StaySignedInLabel);
    }

}