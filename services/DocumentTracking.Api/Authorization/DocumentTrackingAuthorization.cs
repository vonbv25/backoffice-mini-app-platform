using DocumentTracking.Api.Authentication;

namespace DocumentTracking.Api.Authorization;

public static class DocumentTrackingAuthorization
{
    public static async Task<DocumentTrackingAuthorizationResult> RequirePermissionAsync(
        HttpContext httpContext,
        DocumentTrackingAppTokenValidator tokenValidator,
        string requiredPermission,
        CancellationToken cancellationToken)
    {
        var validationResult = await tokenValidator.ValidateAsync(httpContext.Request, cancellationToken);
        if (validationResult.Status != DocumentTrackingAppTokenValidationStatus.Success
            || validationResult.Context is null)
        {
            return DocumentTrackingAuthorizationResult.Unauthorized(validationResult.Error ?? "Token is invalid.");
        }

        if (!validationResult.Context.HasPermission(requiredPermission))
        {
            return DocumentTrackingAuthorizationResult.Forbidden(requiredPermission);
        }

        return DocumentTrackingAuthorizationResult.Success(validationResult.Context);
    }
}
