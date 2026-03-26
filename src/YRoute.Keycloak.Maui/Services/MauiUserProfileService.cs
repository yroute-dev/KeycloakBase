using System.Net.Http.Json;
using YRoute.Keycloak.Base.Services;

namespace YRoute.Keycloak.Maui.Services;

public sealed class MauiUserProfileService : IUserProfileService
{
    private readonly HttpClient _httpClient;

    public MauiUserProfileService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<UserProfileDto> GetAsync()
    {
        var result = await _httpClient.GetFromJsonAsync<UserProfileDto>("api/profile");
        return result ?? new UserProfileDto();
    }

    public async Task<UserProfileDto> SaveAsync(UserProfileDto profile)
    {
        var response = await _httpClient.PutAsJsonAsync("api/profile", profile);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<UserProfileDto>();
        return result ?? profile;
    }

    public async Task UpdateProfileImageAsync(byte[] imageData, string mimeType)
    {
        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(imageData);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mimeType);
        content.Add(fileContent, "file", "profile");

        var response = await _httpClient.PostAsync("api/profile/image", content);
        response.EnsureSuccessStatusCode();
    }
}
