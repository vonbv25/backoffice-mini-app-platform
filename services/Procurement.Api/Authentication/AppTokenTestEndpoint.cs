using Procurement.Api.Authorization;

namespace Procurement.Api.Authentication;

public static class AppTokenTestEndpoint
{
    public static async Task<IResult> HandleAsync(
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await ProcurementAuthorization.RequirePermissionAsync(
            httpContext,
            tokenValidator,
            ProcurementPermissions.View,
            cancellationToken);

        return authorizationResult.Status switch
        {
            ProcurementAuthorizationStatus.Success => Results.Ok(new AppTokenTestResponse(
                Status: "Authorized",
                UserId: authorizationResult.Context!.UserId,
                BusinessUnitId: authorizationResult.Context.BusinessUnitId,
                TeamIds: authorizationResult.Context.TeamIds,
                Permissions: authorizationResult.Context.Permissions)),
            ProcurementAuthorizationStatus.Forbidden => Results.Problem(
                title: "Procurement permission is required.",
                detail: authorizationResult.Error,
                statusCode: StatusCodes.Status403Forbidden),
            _ => Results.Problem(
                title: "Valid procurement app token is required.",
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
