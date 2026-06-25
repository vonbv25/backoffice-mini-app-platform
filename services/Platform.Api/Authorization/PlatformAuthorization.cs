using Platform.Api.Authentication;

namespace Platform.Api.Authorization;

public static class PlatformAuthorization
{
    public static bool IsInRole(this CurrentUserContext userContext, string role) =>
        userContext.Roles.Contains(role, StringComparer.Ordinal);

    public static bool HasPermission(this CurrentUserContext userContext, string permission) =>
        userContext.Permissions.Contains(permission, StringComparer.Ordinal);

    public static IResult ToProblemResult(this CurrentUserContextResolution resolution)
    {
        var statusCode = resolution.Status switch
        {
            CurrentUserContextResolutionStatus.DevelopmentAuthenticationDisabled => StatusCodes.Status501NotImplemented,
            CurrentUserContextResolutionStatus.MissingDevelopmentUserHeader => StatusCodes.Status401Unauthorized,
            CurrentUserContextResolutionStatus.UnknownDevelopmentUser => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError
        };

        return Results.Problem(
            title: resolution.Title,
            detail: resolution.Detail,
            statusCode: statusCode);
    }

    public static IResult AdminRoleRequiredProblem() =>
        Results.Problem(
            title: "Admin role is required.",
            detail: $"The current user must have the {PlatformRoles.Admin} role to access this endpoint.",
            statusCode: StatusCodes.Status403Forbidden);
}
