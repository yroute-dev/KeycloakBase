using KeycloakTest.ApiService.Services;
using YRoute.Keycloak.Base.Services;

// ### Keycloak Login Code
using Microsoft.AspNetCore.Http.HttpResults;

namespace KeycloakTest.ApiService.Endpoints;

public static class UserProfileEndpoints
{
    public static IEndpointRouteBuilder MapUserProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/profile")
            .WithTags("Profile")
            .RequireAuthorization();

        group.MapGet("/", GetProfile)
            .WithName("GetProfile")
            .Produces<UserProfileDto>(StatusCodes.Status200OK);

        group.MapPut("/", SaveProfile)
            .WithName("SaveProfile")
            .Produces<UserProfileDto>(StatusCodes.Status200OK);

        group.MapPost("/image", UpdateProfileImage)
            .WithName("UpdateProfileImage")
            .Produces(StatusCodes.Status204NoContent);

        return app;
    }

    private static async Task<Ok<UserProfileDto>> GetProfile(
        KeycloakTest.ApiService.Services.IUserProfileService profileService,
        IUserContextService userContext,
        CancellationToken cancellationToken)
    {
        var profile = await profileService.GetAsync(userContext.UserId!, cancellationToken);
        return TypedResults.Ok(profile);
    }

    private static async Task<Ok<UserProfileDto>> SaveProfile(
        UserProfileDto profile,
        KeycloakTest.ApiService.Services.IUserProfileService profileService,
        IUserContextService userContext,
        CancellationToken cancellationToken)
    {
        var saved = await profileService.SaveAsync(userContext.UserId!, profile, cancellationToken);
        return TypedResults.Ok(saved);
    }

    private static async Task<IResult> UpdateProfileImage(
        HttpRequest request,
        KeycloakTest.ApiService.Services.IUserProfileService profileService,
        IUserContextService userContext,
        CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType)
        {
            return Results.BadRequest("Missing form data");
        }

        var form = await request.ReadFormAsync(cancellationToken);
        var file = form.Files.FirstOrDefault();
        if (file == null)
        {
            return Results.BadRequest("Missing file");
        }

        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, cancellationToken);
        await profileService.UpdateImageAsync(userContext.UserId!, ms.ToArray(), file.ContentType, cancellationToken);
        return Results.NoContent();
    }
}
