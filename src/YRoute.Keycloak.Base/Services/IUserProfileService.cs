namespace YRoute.Keycloak.Base.Services;

public interface IUserProfileService
{
    Task<UserProfileDto> GetAsync();
    Task<UserProfileDto> SaveAsync(UserProfileDto profile);
    Task UpdateProfileImageAsync(byte[] imageData, string mimeType);
}

public sealed class UserProfileDto
{
    public string? Id { get; set; }
    public string KeycloakUserId { get; set; } = string.Empty;
    public string? ProfileImageBase64 { get; set; }
    public string? ProfileImageMimeType { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? PostalCode { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public string PreferredTimeZone { get; set; } = "Europe/Berlin";
    public string PreferredCulture { get; set; } = "de-DE";
}
