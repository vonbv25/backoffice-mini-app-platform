namespace Procurement.Api.PurchaseRequests;

public enum PurchaseRequestResultStatus
{
    Success,
    NotFound,
    Forbidden,
    Conflict,
    Invalid
}

public sealed record PurchaseRequestResult(
    PurchaseRequestResultStatus Status,
    PurchaseRequestResponse? PurchaseRequest = null,
    IReadOnlyDictionary<string, string[]>? ValidationErrors = null,
    string? Error = null)
{
    public static PurchaseRequestResult Success(PurchaseRequestResponse purchaseRequest) =>
        new(PurchaseRequestResultStatus.Success, purchaseRequest);

    public static PurchaseRequestResult NotFound(Guid id) =>
        new(
            PurchaseRequestResultStatus.NotFound,
            Error: $"No purchase request exists with ID '{id}'.");

    public static PurchaseRequestResult Forbidden(string error) =>
        new(PurchaseRequestResultStatus.Forbidden, Error: error);

    public static PurchaseRequestResult Conflict(string error) =>
        new(PurchaseRequestResultStatus.Conflict, Error: error);

    public static PurchaseRequestResult Invalid(IReadOnlyDictionary<string, string[]> validationErrors) =>
        new(PurchaseRequestResultStatus.Invalid, ValidationErrors: validationErrors);
}
