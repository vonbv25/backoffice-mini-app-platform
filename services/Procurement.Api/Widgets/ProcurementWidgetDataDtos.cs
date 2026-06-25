namespace Procurement.Api.Widgets;

public sealed record PendingApprovalsWidgetDataResponse(
    IReadOnlyCollection<PendingApprovalWidgetItemResponse> Items,
    int Count);

public sealed record PendingApprovalWidgetItemResponse(
    Guid Id,
    string RequestNumber,
    string Title,
    Guid RequesterUserId,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset UpdatedAt);

public sealed record MyPurchaseRequestsWidgetDataResponse(
    IReadOnlyCollection<MyPurchaseRequestWidgetItemResponse> Items,
    int Count);

public sealed record MyPurchaseRequestWidgetItemResponse(
    Guid Id,
    string RequestNumber,
    string Title,
    string Status,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset UpdatedAt);

public sealed record ProcurementRequestStatusWidgetDataResponse(
    int Total,
    IReadOnlyCollection<ChartSegmentResponse> Segments);

public sealed record ChartSegmentResponse(
    string Key,
    string Label,
    int Count);

public sealed record ProcurementSpendTrendWidgetDataResponse(
    IReadOnlyCollection<ChartPointResponse> Points);

public sealed record ChartPointResponse(
    string Label,
    decimal Value);
