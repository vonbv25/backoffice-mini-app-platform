using DocumentTracking.Api.Authorization;

namespace DocumentTracking.Api.Authentication;

public static class AppTokenTestEndpoint
{
    public static async Task<IResult> HandleAsync(
        HttpContext httpContext,
        DocumentTrackingAppTokenValidator tokenValidator,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await DocumentTrackingAuthorization.RequirePermissionAsync(
            httpContext,
            tokenValidator,
            DocumentTrackingPermissions.View,
            cancellationToken);

        return authorizationResult.Status switch
        {
            DocumentTrackingAuthorizationStatus.Success => Results.Ok(new AppTokenTestResponse(
                Status: "Authorized",
                UserId: authorizationResult.Context!.UserId,
                BusinessUnitId: authorizationResult.Context.BusinessUnitId,
                TeamIds: authorizationResult.Context.TeamIds,
                Permissions: authorizationResult.Context.Permissions)),
            DocumentTrackingAuthorizationStatus.Forbidden => Results.Problem(
                title: "Document Tracking permission is required.",
                detail: authorizationResult.Error,
                statusCode: StatusCodes.Status403Forbidden),
            _ => Results.Problem(
                title: "Valid document tracking app token is required.",
                detail: authorizationResult.Error,
                statusCode: StatusCodes.Status401Unauthorized)
        };
    }
}

public sealed record AppTokenTestResponse(
    string Status,
    Guid UserId,
    Guid BusinessUnitId,
    IReadOnlyCollection<Guid> TeamIds,
    IReadOnlyCollection<string> Permissions);
