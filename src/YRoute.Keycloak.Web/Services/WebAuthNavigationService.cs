using Microsoft.AspNetCore.Components;
using YRoute.Keycloak.Base.Services;

namespace YRoute.Keycloak.Web.Services;

public sealed class WebAuthNavigationService : IAuthNavigationService
{
    private readonly NavigationManager _navigation;

    public WebAuthNavigationService(NavigationManager navigation)
    {
        _navigation = navigation;
    }

    public Task LoginAsync(string returnUrl)
    {
        var target = $"/auth/login?returnUrl={Uri.EscapeDataString(returnUrl)}";
        _navigation.NavigateTo(target, forceLoad: true);
        return Task.CompletedTask;
    }

    public Task RegisterAsync(string returnUrl)
    {
        var target = $"/auth/register?returnUrl={Uri.EscapeDataString(returnUrl)}";
        _navigation.NavigateTo(target, forceLoad: true);
        return Task.CompletedTask;
    }

    public Task LogoutAsync()
    {
        _navigation.NavigateTo("/auth/logout", forceLoad: true);
        return Task.CompletedTask;
    }
}
