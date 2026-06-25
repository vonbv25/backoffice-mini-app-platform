using DocumentTracking.Api.Authentication;
using DocumentTracking.Api.Data;
using DocumentTracking.Api.Entities;
using DocumentTracking.Api.Widgets;
using Microsoft.EntityFrameworkCore;

namespace DocumentTracking.Api.Tests.Widgets;

public sealed class DocumentWidgetDataServiceTests
{
    private static readonly Guid UserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000002");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherBusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000099");

    [Fact]
    public async Task Status_summary_counts_documents_by_business_unit()
    {
        await using var dbContext = CreateDbContext();
        SeedDocument(dbContext, "DOC-1", BusinessUnitId, DocumentStatus.Received);
        SeedDocument(dbContext, "DOC-2", BusinessUnitId, DocumentStatus.Approved);
        SeedDocument(dbContext, "DOC-3", OtherBusinessUnitId, DocumentStatus.Approved);
        await dbContext.SaveChangesAsync();
        var service = new DocumentWidgetDataService(dbContext);

        var data = await service.GetStatusSummaryAsync(CreateContext(), CancellationToken.None);

        Assert.Equal(2, data.Total);
        Assert.Equal(1, data.Segments.Single(segment => segment.Key == DocumentStatus.Received).Count);
        Assert.Equal(1, data.Segments.Single(segment => segment.Key == DocumentStatus.Approved).Count);
        Assert.Equal(0, data.Segments.Single(segment => segment.Key == DocumentStatus.Rejected).Count);
    }

    [Fact]
    public async Task Aging_groups_open_documents_and_ignores_archived_items()
    {
        await using var dbContext = CreateDbContext();
        SeedDocument(dbContext, "DOC-1", BusinessUnitId, DocumentStatus.InReview, DateTimeOffset.UtcNow.AddDays(-1));
        SeedDocument(dbContext, "DOC-2", BusinessUnitId, DocumentStatus.Received, DateTimeOffset.UtcNow.AddDays(-9));
        SeedDocument(dbContext, "DOC-3", BusinessUnitId, DocumentStatus.Archived, DateTimeOffset.UtcNow.AddDays(-20));
        await dbContext.SaveChangesAsync();
        var service = new DocumentWidgetDataService(dbContext);

        var data = await service.GetAgingAsync(CreateContext(), CancellationToken.None);

        Assert.Equal(1, data.Points.Single(point => point.Label == "0-2 days").Value);
        Assert.Equal(1, data.Points.Single(point => point.Label == "8-14 days").Value);
        Assert.Equal(0, data.Points.Single(point => point.Label == "15+ days").Value);
    }

    private static DocumentTrackingDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<DocumentTrackingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static DocumentTrackingAppTokenContext CreateContext() =>
        new(
            UserId,
            AppId,
            "document-tracking",
            BusinessUnitId,
            TeamIds: [],
            Permissions: ["document_tracking.view"]);

    private static void SeedDocument(
        DocumentTrackingDbContext dbContext,
        string documentNumber,
        Guid businessUnitId,
        string status,
        DateTimeOffset? receivedAt = null)
    {
        dbContext.Documents.Add(new DocumentRecord
        {
            Id = Guid.NewGuid(),
            DocumentNumber = documentNumber,
            Title = documentNumber,
            DocumentType = "Policy",
            Status = status,
            OwnerUserId = UserId,
            BusinessUnitId = businessUnitId,
            ReceivedAt = receivedAt ?? DateTimeOffset.UtcNow.AddDays(-1)
        });
    }
}
