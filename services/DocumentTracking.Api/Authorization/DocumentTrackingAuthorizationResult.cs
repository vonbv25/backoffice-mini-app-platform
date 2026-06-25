using DocumentTracking.Api.Authentication;

namespace DocumentTracking.Api.Authorization;

public enum DocumentTrackingAuthorizationStatus
{
    Success,
    Unauthorized,
    Forbidden
}

public sealed record DocumentTrackingAuthorizationResult(
    DocumentTrackingAuthorizationStatus Status,
    DocumentTrackingAppTokenContext? Context = null,
    string? Error = null,
    string? RequiredPermission = null)
{
    public static DocumentTrackingAuthorizationResult Success(DocumentTrackingAppTokenContext context) =>
        new(DocumentTrackingAuthorizationStatus.Success, context);

    public static DocumentTrackingAuthorizationResult Unauthorized(string error) =>
        new(DocumentTrackingAuthorizationStatus.Unauthorized, Error: error);

    public static DocumentTrackingAuthorizationResult Forbidden(string requiredPermission) =>
        new(
            DocumentTrackingAuthorizationStatus.Forbidden,
            Error: $"Permission '{requiredPermission}' is required.",
            RequiredPermission: requiredPermission);
}
