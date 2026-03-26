using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using YRoute.Keycloak.Base.Services;

namespace YRoute.Keycloak.Web.Services;

public class AuthService : IAuthService
{
    private readonly AuthenticationStateProvider _authStateProvider;
    private readonly IUserProfileService _profileService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        AuthenticationStateProvider authStateProvider,
        IUserProfileService profileService,
        ILogger<AuthService> logger)
    {
        _authStateProvider = authStateProvider;
        _profileService = profileService;
        _logger = logger;
    }

    public async Task<bool> IsAuthenticatedAsync()
    {
        var state = await _authStateProvider.GetAuthenticationStateAsync();
        return state.User.Identity?.IsAuthenticated ?? false;
    }

    public async Task<ClaimsPrincipal?> GetCurrentUserAsync()
    {
        var state = await _authStateProvider.GetAuthenticationStateAsync();
        return state.User;
    }

    public async Task<string?> GetUsernameAsync()
    {
        var user = await GetCurrentUserAsync();
        return user?.FindFirst("preferred_username")?.Value
            ?? user?.FindFirst(ClaimTypes.Name)?.Value;
    }

    public async Task<string?> GetEmailAsync()
    {
        var user = await GetCurrentUserAsync();
        return user?.FindFirst(ClaimTypes.Email)?.Value
            ?? user?.FindFirst("email")?.Value;
    }

    public async Task<IReadOnlyList<string>> GetRolesAsync()
    {
        var user = await GetCurrentUserAsync();
        if (user == null) return Array.Empty<string>();

        var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var roleClaims = user.FindAll(ClaimTypes.Role);
        foreach (var claim in roleClaims)
        {
            roles.Add(claim.Value);
        }

        var keycloakRoles = user.FindAll("role");
        foreach (var claim in keycloakRoles)
        {
            roles.Add(claim.Value);
        }

        return roles.ToList().AsReadOnly();
    }

    public async Task<bool> HasRoleAsync(string role)
    {
        var roles = await GetRolesAsync();
        return roles.Contains(role, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<string?> GetProfileImageUrlAsync()
    {
        try
        {
            var user = await GetCurrentUserAsync();
            var userId = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? user?.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userId)) return null;

            var profile = await _profileService.GetAsync();
            if (profile.ProfileImageBase64 != null && profile.ProfileImageMimeType != null)
            {
                return $"data:{profile.ProfileImageMimeType};base64,{profile.ProfileImageBase64}";
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Fehler beim Laden des Profilbildes");
        }

        return null;
    }
}
