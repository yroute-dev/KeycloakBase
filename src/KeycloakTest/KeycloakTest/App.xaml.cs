using YRoute.Keycloak.Maui.Services;

namespace KeycloakTest;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new MainPage()) { Title = "KeycloakTest" };
    }

    protected override void OnAppLinkRequestReceived(Uri uri)
    {
        base.OnAppLinkRequestReceived(uri);

        MauiAppServices.SetPendingUri(uri); // ### Keycloak Login Code
    }
}
