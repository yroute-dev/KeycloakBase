using YRoute.Keycloak.Maui.Services;
using Microsoft.Maui;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using Windows.ApplicationModel.Activation;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace KeycloakTest.WinUI;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : MauiWinUIApplication
{
    private const string AppInstanceKey = "KeycloakTest";

    /// <summary>
    /// Initializes the singleton application object.  This is the first line of authored code
    /// executed, and as such is the logical equivalent of main() or WinMain().
    /// </summary>
    public App()
    {
        var mainInstance = AppInstance.FindOrRegisterForKey(AppInstanceKey);
        if (!mainInstance.IsCurrent)
        {
            _ = mainInstance.RedirectActivationToAsync(AppInstance.GetCurrent().GetActivatedEventArgs());
            Environment.Exit(0);
            return;
        }

        AppInstance.GetCurrent().Activated += OnAppActivated;
        this.InitializeComponent();
        OnAppActivated(this, AppInstance.GetCurrent().GetActivatedEventArgs());
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    private void OnAppActivated(object? sender, AppActivationArguments args)
    {
        if (args.Kind != ExtendedActivationKind.Protocol)
        {
            return;
        }

        if (args.Data is ProtocolActivatedEventArgs protocolArgs && protocolArgs.Uri != null)
        {
            MauiAppServices.SetPendingUri(protocolArgs.Uri); // ### Keycloak Login Code
        }
    }

}

