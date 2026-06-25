using Microsoft.EntityFrameworkCore;
using Procurement.Api.Authentication;
using Procurement.Api.Data;
using Procurement.Api.Entities;

namespace Procurement.Api.Widgets;

public sealed class ProcurementWidgetDataService(ProcurementDbContext dbContext)
{
    private const int MaximumItems = 10;

    public async Task<PendingApprovalsWidgetDataResponse> GetPendingApprovalsAsync(
        ProcurementAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var query = dbContext.PurchaseRequests
            .AsNoTracking()
            .Where(request =>
                request.BusinessUnitId == context.BusinessUnitId
                && request.Status == PurchaseRequestStatus.Submitted);
        var items = dbContext.Database.IsSqlite()
            ? (await query.ToArrayAsync(cancellationToken))
                .OrderBy(request => request.SubmittedAt)
                .ThenByDescending(request => request.UpdatedAt)
                .Take(MaximumItems)
                .Select(request => new PendingApprovalWidgetItemResponse(
                    request.Id,
                    request.RequestNumber,
                    request.Title,
                    request.RequesterUserId,
                    request.SubmittedAt,
                    request.UpdatedAt))
                .ToArray()
            : await query
                .OrderBy(request => request.SubmittedAt)
                .ThenByDescending(request => request.UpdatedAt)
                .Take(MaximumItems)
                .Select(request => new PendingApprovalWidgetItemResponse(
                    request.Id,
                    request.RequestNumber,
                    request.Title,
                    request.RequesterUserId,
                    request.SubmittedAt,
                    request.UpdatedAt))
                .ToArrayAsync(cancellationToken);

        return new PendingApprovalsWidgetDataResponse(items, items.Length);
    }

    public async Task<MyPurchaseRequestsWidgetDataResponse> GetMyPurchaseRequestsAsync(
        ProcurementAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var query = dbContext.PurchaseRequests
            .AsNoTracking()
            .Where(request =>
                request.BusinessUnitId == context.BusinessUnitId
                && request.RequesterUserId == context.UserId);
        var items = dbContext.Database.IsSqlite()
            ? (await query.ToArrayAsync(cancellationToken))
                .OrderByDescending(request => request.UpdatedAt)
                .ThenByDescending(request => request.CreatedAt)
                .Take(MaximumItems)
                .Select(request => new MyPurchaseRequestWidgetItemResponse(
                    request.Id,
                    request.RequestNumber,
                    request.Title,
                    request.Status,
                    request.SubmittedAt,
                    request.UpdatedAt))
                .ToArray()
            : await query
                .OrderByDescending(request => request.UpdatedAt)
                .ThenByDescending(request => request.CreatedAt)
                .Take(MaximumItems)
                .Select(request => new MyPurchaseRequestWidgetItemResponse(
                    request.Id,
                    request.RequestNumber,
                    request.Title,
                    request.Status,
                    request.SubmittedAt,
                    request.UpdatedAt))
                .ToArrayAsync(cancellationToken);

        return new MyPurchaseRequestsWidgetDataResponse(items, items.Length);
    }

    public async Task<ProcurementRequestStatusWidgetDataResponse> GetRequestStatusAsync(
        ProcurementAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var statusCounts = await dbContext.PurchaseRequests
            .AsNoTracking()
            .Where(request => request.BusinessUnitId == context.BusinessUnitId)
            .GroupBy(request => request.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToArrayAsync(cancellationToken);

        var countsByStatus = statusCounts.ToDictionary(item => item.Status, item => item.Count, StringComparer.Ordinal);
        var segments = new[]
        {
            CreateSegment(PurchaseRequestStatus.Draft, "Draft", countsByStatus),
            CreateSegment(PurchaseRequestStatus.Submitted, "Submitted", countsByStatus),
            CreateSegment(PurchaseRequestStatus.Approved, "Approved", countsByStatus),
            CreateSegment(PurchaseRequestStatus.Rejected, "Rejected", countsByStatus)
        };

        return new ProcurementRequestStatusWidgetDataResponse(
            segments.Sum(segment => segment.Count),
            segments);
    }

    public async Task<ProcurementSpendTrendWidgetDataResponse> GetSpendTrendAsync(
        ProcurementAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var start = new DateTimeOffset(
            DateTimeOffset.UtcNow.Year,
            DateTimeOffset.UtcNow.Month,
            1,
            0,
            0,
            0,
            TimeSpan.Zero).AddMonths(-5);
        var query = dbContext.PurchaseRequests
            .AsNoTracking()
            .Include(request => request.Items)
            .Where(request => request.BusinessUnitId == context.BusinessUnitId);
        var requests = dbContext.Database.IsSqlite()
            ? (await query.ToArrayAsync(cancellationToken))
                .Where(request => request.CreatedAt >= start)
                .ToArray()
            : await query
                .Where(request => request.CreatedAt >= start)
                .ToArrayAsync(cancellationToken);

        var totalsByMonth = requests
            .GroupBy(request => new DateTimeOffset(request.CreatedAt.Year, request.CreatedAt.Month, 1, 0, 0, 0, TimeSpan.Zero))
            .ToDictionary(
                group => group.Key,
                group => group.Sum(request => request.Items.Sum(item => item.Quantity * item.UnitPrice)));

        var points = Enumerable.Range(0, 6)
            .Select(offset => start.AddMonths(offset))
            .Select(month => new ChartPointResponse(
                month.ToString("MMM"),
                totalsByMonth.GetValueOrDefault(month)))
            .ToArray();

        return new ProcurementSpendTrendWidgetDataResponse(points);
    }

    private static ChartSegmentResponse CreateSegment(
        string status,
        string label,
        IReadOnlyDictionary<string, int> countsByStatus) =>
        new(status, label, countsByStatus.GetValueOrDefault(status));
}
