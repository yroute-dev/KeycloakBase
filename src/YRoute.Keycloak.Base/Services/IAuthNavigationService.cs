namespace YRoute.Keycloak.Base.Services;

public interface IAuthNavigationService
{
    Task LoginAsync(string returnUrl);
    Task RegisterAsync(string returnUrl);
    Task LogoutAsync();
}
