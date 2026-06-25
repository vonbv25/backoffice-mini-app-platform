using Procurement.Api.Authentication;

namespace Procurement.Api.Authorization;

public static class ProcurementAuthorization
{
    public static async Task<ProcurementAuthorizationResult> RequirePermissionAsync(
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        string requiredPermission,
        CancellationToken cancellationToken)
    {
        var validationResult = await tokenValidator.ValidateAsync(httpContext.Request, cancellationToken);
        if (validationResult.Status != ProcurementAppTokenValidationStatus.Success
            || validationResult.Context is null)
        {
            return ProcurementAuthorizationResult.Unauthorized(validationResult.Error ?? "Token is invalid.");
        }

        if (!validationResult.Context.HasPermission(requiredPermission))
        {
            return ProcurementAuthorizationResult.Forbidden(requiredPermission);
        }

        return ProcurementAuthorizationResult.Success(validationResult.Context);
    }
}
