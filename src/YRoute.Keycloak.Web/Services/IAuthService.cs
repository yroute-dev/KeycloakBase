using System.Security.Claims;

namespace YRoute.Keycloak.Web.Services;

public interface IAuthService
{
    Task<bool> IsAuthenticatedAsync();
    Task<ClaimsPrincipal?> GetCurrentUserAsync();
    Task<string?> GetUsernameAsync();
    Task<string?> GetEmailAsync();
    Task<IReadOnlyList<string>> GetRolesAsync();
    Task<bool> HasRoleAsync(string role);
    Task<string?> GetProfileImageUrlAsync();
}
