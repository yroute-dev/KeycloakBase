using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using YRoute.Keycloak.Base.Services;

namespace YRoute.Keycloak.Web.Services;

public class UserProfileService : IUserProfileService
{
    private readonly IMongoCollection<UserProfileDocument> _collection;
    private readonly ILogger<UserProfileService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private const string CollectionName = "userprofiles";

    public UserProfileService(
        IMongoClient mongoClient,
        ILogger<UserProfileService> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        var database = mongoClient.GetDatabase("keycloaktest");
        _collection = database.GetCollection<UserProfileDocument>(CollectionName);
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;

        CreateIndexes();
    }

    private void CreateIndexes()
    {
        try
        {
            var indexKeys = Builders<UserProfileDocument>.IndexKeys
                .Ascending(x => x.KeycloakUserId);
            _collection.Indexes.CreateOne(
                new CreateIndexModel<UserProfileDocument>(indexKeys,
                    new CreateIndexOptions { Unique = true }));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Index existiert möglicherweise bereits");
        }
    }

    public async Task<UserProfileDto> GetAsync()
    {
        var userId = GetUserId();
        var doc = await _collection
            .Find(x => x.KeycloakUserId == userId)
            .FirstOrDefaultAsync();

        if (doc == null)
        {
            return new UserProfileDto
            {
                KeycloakUserId = userId
            };
        }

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

    public async Task<UserProfileDto> SaveAsync(UserProfileDto profile)
    {
        var userId = GetUserId();
        var doc = new UserProfileDocument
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

        doc.CreatedAt = doc.CreatedAt == default ? DateTime.UtcNow : doc.CreatedAt;
        await _collection.ReplaceOneAsync(
            x => x.KeycloakUserId == userId,
            doc,
            new ReplaceOptions { IsUpsert = true });

        var saved = await _collection
            .Find(x => x.KeycloakUserId == userId)
            .FirstOrDefaultAsync();

        profile.Id = saved?.Id;
        profile.KeycloakUserId = userId;
        return profile;
    }

    public async Task UpdateProfileImageAsync(byte[] imageData, string mimeType)
    {
        var userId = GetUserId();
        var base64 = Convert.ToBase64String(imageData);

        var update = Builders<UserProfileDocument>.Update
            .Set(x => x.ProfileImageBase64, base64)
            .Set(x => x.ProfileImageMimeType, mimeType)
            .Set(x => x.UpdatedAt, DateTime.UtcNow)
            .SetOnInsert(x => x.KeycloakUserId, userId)
            .SetOnInsert(x => x.CreatedAt, DateTime.UtcNow);

        await _collection.UpdateOneAsync(
            x => x.KeycloakUserId == userId,
            update,
            new UpdateOptions { IsUpsert = true });
    }

    private string GetUserId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userId = user?.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new InvalidOperationException("User is not authenticated.");
        }

        return userId;
    }
}

internal class UserProfileDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("keycloakUserId")]
    public required string KeycloakUserId { get; set; }

    [BsonElement("profileImageBase64")]
    public string? ProfileImageBase64 { get; set; }

    [BsonElement("profileImageMimeType")]
    public string? ProfileImageMimeType { get; set; }

    [BsonElement("addressLine1")]
    public string? AddressLine1 { get; set; }

    [BsonElement("addressLine2")]
    public string? AddressLine2 { get; set; }

    [BsonElement("postalCode")]
    public string? PostalCode { get; set; }

    [BsonElement("city")]
    public string? City { get; set; }

    [BsonElement("country")]
    public string? Country { get; set; }

    [BsonElement("preferredTimeZone")]
    public string PreferredTimeZone { get; set; } = "Europe/Berlin";

    [BsonElement("preferredCulture")]
    public string PreferredCulture { get; set; } = "de-DE";

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("updatedAt")]
    public DateTime? UpdatedAt { get; set; }
}
