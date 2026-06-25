namespace Procurement.Api.PurchaseRequests;

public sealed record CreatePurchaseRequestRequest(
    string? Title,
    string? Description,
    IReadOnlyCollection<CreatePurchaseRequestItemRequest>? Items);

public sealed record CreatePurchaseRequestItemRequest(
    string? Description,
    decimal Quantity,
    decimal UnitPrice,
    string? Currency);

public sealed record PurchaseRequestDecisionRequest(string? Comments);

public sealed record PurchaseRequestResponse(
    Guid Id,
    string RequestNumber,
    Guid BusinessUnitId,
    Guid RequesterUserId,
    string Title,
    string? Description,
    string Status,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyCollection<PurchaseRequestItemResponse> Items,
    IReadOnlyCollection<ProcurementApprovalResponse> Approvals);

public sealed record PurchaseRequestItemResponse(
    Guid Id,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    string Currency);

public sealed record ProcurementApprovalResponse(
    Guid Id,
    Guid ApproverUserId,
    string Decision,
    string? Comments,
    DateTimeOffset? DecidedAt);
