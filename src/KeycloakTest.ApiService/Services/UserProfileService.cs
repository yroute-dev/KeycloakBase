using KeycloakTest.ApiService.Models;
using YRoute.Keycloak.Base.Services;

// ### Keycloak Login Code
using MongoDB.Driver;

namespace KeycloakTest.ApiService.Services;

public interface IUserProfileService
{
    Task<UserProfileDto> GetAsync(string userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> SaveAsync(string userId, UserProfileDto profile, CancellationToken cancellationToken = default);
    Task UpdateImageAsync(string userId, byte[] imageData, string mimeType, CancellationToken cancellationToken = default);
}

public sealed class UserProfileService : IUserProfileService
{
    private const string CollectionName = "userprofiles";
    private readonly IMongoCollection<UserProfile> _collection;

    public UserProfileService(IMongoDatabase database)
    {
        _collection = database.GetCollection<UserProfile>(CollectionName);
    }

    public async Task<UserProfileDto> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var doc = await _collection.Find(x => x.KeycloakUserId == userId)
            .FirstOrDefaultAsync(cancellationToken);

        if (doc == null)
        {
            return new UserProfileDto { KeycloakUserId = userId };
        }

        return Map(doc);
    }

    public async Task<UserProfileDto> SaveAsync(string userId, UserProfileDto profile, CancellationToken cancellationToken = default)
    {
        var doc = new UserProfile
        {
            Id = profile.Id,
            KeycloakUserId = userId,
            ProfileImageBase64 = profile.ProfileImageBase64,
            ProfileImageMimeType = profile.ProfileImageMimeType,
            AddressLine1 = profile.AddressLine1,
            AddressLine2 = profile.AddressLine2,
            PostalCode = profile.PostalCode,
            City = profile.City,
            Country = profile.Country,
            PreferredTimeZone = profile.PreferredTimeZone,
            PreferredCulture = profile.PreferredCulture,
            UpdatedAt = DateTime.UtcNow
        };

        if (string.IsNullOrWhiteSpace(doc.Id))
        {
            doc.CreatedAt = DateTime.UtcNow;
            await _collection.InsertOneAsync(doc, cancellationToken: cancellationToken);
        }
        else
        {
            await _collection.ReplaceOneAsync(x => x.Id == doc.Id, doc, new ReplaceOptions { IsUpsert = true }, cancellationToken);
        }

        profile.Id = doc.Id;
        profile.KeycloakUserId = userId;
        return profile;
    }

    public async Task UpdateImageAsync(string userId, byte[] imageData, string mimeType, CancellationToken cancellationToken = default)
    {
        var base64 = Convert.ToBase64String(imageData);
        var update = Builders<UserProfile>.Update
            .Set(x => x.ProfileImageBase64, base64)
            .Set(x => x.ProfileImageMimeType, mimeType)
            .Set(x => x.UpdatedAt, DateTime.UtcNow)
            .SetOnInsert(x => x.KeycloakUserId, userId)
            .SetOnInsert(x => x.CreatedAt, DateTime.UtcNow);

        await _collection.UpdateOneAsync(x => x.KeycloakUserId == userId, update, new UpdateOptions { IsUpsert = true }, cancellationToken);
    }

    private static UserProfileDto Map(UserProfile doc)
    {
        return new UserProfileDto
        {
            Id = doc.Id,
            KeycloakUserId = doc.KeycloakUserId,
            ProfileImageBase64 = doc.ProfileImageBase64,
            ProfileImageMimeType = doc.ProfileImageMimeType,
            AddressLine1 = doc.AddressLine1,
            AddressLine2 = doc.AddressLine2,
            PostalCode = doc.PostalCode,
            City = doc.City,
            Country = doc.Country,
            PreferredTimeZone = doc.PreferredTimeZone,
            PreferredCulture = doc.PreferredCulture
        };
    }
}
