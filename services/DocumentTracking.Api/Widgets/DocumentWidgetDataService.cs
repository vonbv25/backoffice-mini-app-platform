using DocumentTracking.Api.Authentication;
using DocumentTracking.Api.Data;
using DocumentTracking.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocumentTracking.Api.Widgets;

public sealed class DocumentWidgetDataService(DocumentTrackingDbContext dbContext)
{
    public async Task<DocumentStatusWidgetDataResponse> GetStatusSummaryAsync(
        DocumentTrackingAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var statusCounts = await dbContext.Documents
            .AsNoTracking()
            .Where(document => document.BusinessUnitId == context.BusinessUnitId)
            .GroupBy(document => document.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToArrayAsync(cancellationToken);

        var countsByStatus = statusCounts.ToDictionary(item => item.Status, item => item.Count, StringComparer.Ordinal);
        var segments = new[]
        {
            CreateSegment(DocumentStatus.Received, "Received", countsByStatus),
            CreateSegment(DocumentStatus.InReview, "In review", countsByStatus),
            CreateSegment(DocumentStatus.Approved, "Approved", countsByStatus),
            CreateSegment(DocumentStatus.Rejected, "Rejected", countsByStatus),
            CreateSegment(DocumentStatus.Archived, "Archived", countsByStatus)
        };

        return new DocumentStatusWidgetDataResponse(
            segments.Sum(segment => segment.Count),
            segments);
    }

    public async Task<DocumentAgingWidgetDataResponse> GetAgingAsync(
        DocumentTrackingAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var openDocuments = await dbContext.Documents
            .AsNoTracking()
            .Where(document =>
                document.BusinessUnitId == context.BusinessUnitId
                && document.Status != DocumentStatus.Archived)
            .Select(document => document.ReceivedAt)
            .ToArrayAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var buckets = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["0-2 days"] = 0,
            ["3-7 days"] = 0,
            ["8-14 days"] = 0,
            ["15+ days"] = 0
        };

        foreach (var receivedAt in openDocuments)
        {
            var age = Math.Max(0, (now - receivedAt).TotalDays);
            var bucket = age switch
            {
                <= 2 => "0-2 days",
                <= 7 => "3-7 days",
                <= 14 => "8-14 days",
                _ => "15+ days"
            };
            buckets[bucket]++;
        }

        return new DocumentAgingWidgetDataResponse(
            buckets.Select(item => new ChartPointResponse(item.Key, item.Value)).ToArray());
    }

    private static ChartSegmentResponse CreateSegment(
        string status,
        string label,
        IReadOnlyDictionary<string, int> countsByStatus) =>
        new(status, label, countsByStatus.GetValueOrDefault(status));
}
