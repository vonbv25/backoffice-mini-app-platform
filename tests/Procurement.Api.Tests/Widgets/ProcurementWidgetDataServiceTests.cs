using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Procurement.Api.Authentication;
using Procurement.Api.Data;
using Procurement.Api.Entities;
using Procurement.Api.Widgets;

namespace Procurement.Api.Tests.Widgets;

public sealed class ProcurementWidgetDataServiceTests
{
    private static readonly Guid UserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid OtherUserId = Guid.Parse("01000000-0000-0000-0000-000000000003");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000001");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherBusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000099");

    [Fact]
    public async Task Pending_approvals_are_scoped_to_business_unit_and_submitted_status()
    {
        await using var dbContext = CreateDbContext();
        SeedRequest(dbContext, "PR-1", UserId, BusinessUnitId, PurchaseRequestStatus.Submitted);
        SeedRequest(dbContext, "PR-2", UserId, BusinessUnitId, PurchaseRequestStatus.Draft);
        SeedRequest(dbContext, "PR-3", UserId, OtherBusinessUnitId, PurchaseRequestStatus.Submitted);
        await dbContext.SaveChangesAsync();
        var service = new ProcurementWidgetDataService(dbContext);

        var data = await service.GetPendingApprovalsAsync(CreateContext(), CancellationToken.None);

        var item = Assert.Single(data.Items);
        Assert.Equal("PR-1", item.RequestNumber);
    }

    [Fact]
    public async Task My_purchase_requests_are_scoped_to_business_unit_and_token_user()
    {
        await using var dbContext = CreateDbContext();
        SeedRequest(dbContext, "PR-1", UserId, BusinessUnitId, PurchaseRequestStatus.Submitted);
        SeedRequest(dbContext, "PR-2", OtherUserId, BusinessUnitId, PurchaseRequestStatus.Submitted);
        SeedRequest(dbContext, "PR-3", UserId, OtherBusinessUnitId, PurchaseRequestStatus.Submitted);
        await dbContext.SaveChangesAsync();
        var service = new ProcurementWidgetDataService(dbContext);

        var data = await service.GetMyPurchaseRequestsAsync(CreateContext(), CancellationToken.None);

        var item = Assert.Single(data.Items);
        Assert.Equal("PR-1", item.RequestNumber);
    }

    [Fact]
    public async Task Request_status_counts_requests_by_business_unit()
    {
        await using var dbContext = CreateDbContext();
        SeedRequest(dbContext, "PR-1", UserId, BusinessUnitId, PurchaseRequestStatus.Draft);
        SeedRequest(dbContext, "PR-2", UserId, BusinessUnitId, PurchaseRequestStatus.Approved);
        SeedRequest(dbContext, "PR-3", UserId, OtherBusinessUnitId, PurchaseRequestStatus.Rejected);
        await dbContext.SaveChangesAsync();
        var service = new ProcurementWidgetDataService(dbContext);

        var data = await service.GetRequestStatusAsync(CreateContext(), CancellationToken.None);

        Assert.Equal(2, data.Total);
        Assert.Equal(1, data.Segments.Single(segment => segment.Key == PurchaseRequestStatus.Draft).Count);
        Assert.Equal(1, data.Segments.Single(segment => segment.Key == PurchaseRequestStatus.Approved).Count);
        Assert.Equal(0, data.Segments.Single(segment => segment.Key == PurchaseRequestStatus.Rejected).Count);
    }

    [Fact]
    public async Task Spend_trend_sums_recent_request_item_values_by_business_unit()
    {
        await using var dbContext = CreateDbContext();
        SeedRequest(dbContext, "PR-1", UserId, BusinessUnitId, PurchaseRequestStatus.Approved, itemValue: 1200);
        SeedRequest(dbContext, "PR-2", UserId, BusinessUnitId, PurchaseRequestStatus.Submitted, itemValue: 300);
        SeedRequest(dbContext, "PR-3", UserId, OtherBusinessUnitId, PurchaseRequestStatus.Approved, itemValue: 9000);
        await dbContext.SaveChangesAsync();
        var service = new ProcurementWidgetDataService(dbContext);

        var data = await service.GetSpendTrendAsync(CreateContext(), CancellationToken.None);

        Assert.Equal(6, data.Points.Count);
        Assert.Equal(1500, data.Points.Sum(point => point.Value));
    }

    [Fact]
    public async Task Sqlite_widget_lists_order_requests_without_provider_translation_error()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var dbContext = CreateSqliteDbContext(connection);
        await dbContext.Database.EnsureCreatedAsync();
        SeedRequest(dbContext, "PR-1", UserId, BusinessUnitId, PurchaseRequestStatus.Submitted);
        await dbContext.SaveChangesAsync();
        var service = new ProcurementWidgetDataService(dbContext);

        var pendingApprovals = await service.GetPendingApprovalsAsync(CreateContext(), CancellationToken.None);
        var myRequests = await service.GetMyPurchaseRequestsAsync(CreateContext(), CancellationToken.None);

        Assert.Equal("PR-1", Assert.Single(pendingApprovals.Items).RequestNumber);
        Assert.Equal("PR-1", Assert.Single(myRequests.Items).RequestNumber);
    }

    private static ProcurementDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<ProcurementDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static ProcurementDbContext CreateSqliteDbContext(SqliteConnection connection) =>
        new(new DbContextOptionsBuilder<ProcurementDbContext>()
            .UseSqlite(connection)
            .Options);

    private static ProcurementAppTokenContext CreateContext() =>
        new(
            UserId,
            AppId,
            "procurement",
            BusinessUnitId,
            TeamIds: [],
            Permissions:
            [
                "procurement.view",
                "procurement.approve_request"
            ]);

    private static void SeedRequest(
        ProcurementDbContext dbContext,
        string requestNumber,
        Guid requesterUserId,
        Guid businessUnitId,
        string status,
        decimal? itemValue = null)
    {
        var request = new PurchaseRequest
        {
            Id = Guid.NewGuid(),
            BusinessUnitId = businessUnitId,
            RequesterUserId = requesterUserId,
            RequestNumber = requestNumber,
            Title = requestNumber,
            Status = status,
            SubmittedAt = status == PurchaseRequestStatus.Submitted ? DateTimeOffset.UtcNow : null
        };

        if (itemValue is not null)
        {
            request.Items.Add(new PurchaseRequestItem
            {
                Id = Guid.NewGuid(),
                Description = $"{requestNumber} item",
                Quantity = 1,
                UnitPrice = itemValue.Value,
                Currency = "USD"
            });
        }

        dbContext.PurchaseRequests.Add(request);
    }
}
