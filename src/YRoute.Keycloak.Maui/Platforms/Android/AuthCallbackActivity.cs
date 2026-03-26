#if ANDROID
using Android.App;
using Android.Content;
using Android.Content.PM;
using Microsoft.Maui.Authentication;

namespace YRoute.Keycloak.Maui.Platforms.Android;

[Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = "keycloaktest",
    DataHost = "callback")]
public class AuthCallbackActivity : WebAuthenticatorCallbackActivity
{
}
#endif
