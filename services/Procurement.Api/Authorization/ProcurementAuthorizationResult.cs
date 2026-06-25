using Procurement.Api.Authentication;

namespace Procurement.Api.Authorization;

public enum ProcurementAuthorizationStatus
{
    Success,
    Unauthorized,
    Forbidden
}

public sealed record ProcurementAuthorizationResult(
    ProcurementAuthorizationStatus Status,
    ProcurementAppTokenContext? Context = null,
    string? Error = null,
    string? RequiredPermission = null)
{
    public static ProcurementAuthorizationResult Success(ProcurementAppTokenContext context) =>
        new(ProcurementAuthorizationStatus.Success, context);

    public static ProcurementAuthorizationResult Unauthorized(string error) =>
        new(ProcurementAuthorizationStatus.Unauthorized, Error: error);

    public static ProcurementAuthorizationResult Forbidden(string requiredPermission) =>
        new(
            ProcurementAuthorizationStatus.Forbidden,
            Error: $"Permission '{requiredPermission}' is required.",
            RequiredPermission: requiredPermission);
}
