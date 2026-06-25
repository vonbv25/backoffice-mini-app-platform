using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Procurement.Api.Authentication;
using Procurement.Api.Data;
using Procurement.Api.Entities;
using Procurement.Api.PurchaseRequests;

namespace Procurement.Api.Tests.PurchaseRequests;

public sealed class PurchaseRequestServiceTests
{
    private static readonly Guid UserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid ApproverUserId = Guid.Parse("01000000-0000-0000-0000-000000000001");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000001");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherBusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000099");

    [Fact]
    public async Task Create_uses_token_user_and_business_unit_claims()
    {
        await using var dbContext = CreateDbContext();
        var service = new PurchaseRequestService(dbContext);

        var result = await service.CreateAsync(CreateRequest(), CreateContext(), CancellationToken.None);

        Assert.Equal(PurchaseRequestResultStatus.Success, result.Status);
        Assert.NotNull(result.PurchaseRequest);
        Assert.Equal(UserId, result.PurchaseRequest.RequesterUserId);
        Assert.Equal(BusinessUnitId, result.PurchaseRequest.BusinessUnitId);
        Assert.Equal(PurchaseRequestStatus.Draft, result.PurchaseRequest.Status);
        Assert.Single(result.PurchaseRequest.Items);

        var stored = await dbContext.PurchaseRequests.Include(request => request.Items).SingleAsync();
        Assert.Equal(UserId, stored.RequesterUserId);
        Assert.Equal(BusinessUnitId, stored.BusinessUnitId);
        Assert.Single(stored.Items);
    }

    [Fact]
    public async Task Submit_changes_own_draft_request_to_submitted()
    {
        await using var dbContext = CreateDbContext();
        var service = new PurchaseRequestService(dbContext);
        var created = await service.CreateAsync(CreateRequest(), CreateContext(), CancellationToken.None);

        var result = await service.SubmitAsync(
            created.PurchaseRequest!.Id,
            CreateContext(),
            CancellationToken.None);

        Assert.Equal(PurchaseRequestResultStatus.Success, result.Status);
        Assert.Equal(PurchaseRequestStatus.Submitted, result.PurchaseRequest!.Status);
        Assert.NotNull(result.PurchaseRequest.SubmittedAt);
    }

    [Fact]
    public async Task Submit_rejects_requests_owned_by_another_user()
    {
        await using var dbContext = CreateDbContext();
        var service = new PurchaseRequestService(dbContext);
        var created = await service.CreateAsync(CreateRequest(), CreateContext(), CancellationToken.None);

        var result = await service.SubmitAsync(
            created.PurchaseRequest!.Id,
            CreateContext(Guid.Parse("01000000-0000-0000-0000-000000000099")),
            CancellationToken.None);

        Assert.Equal(PurchaseRequestResultStatus.Forbidden, result.Status);
    }

    [Fact]
    public async Task Approve_and_reject_submitted_requests_create_decision_records()
    {
        await using var dbContext = CreateDbContext();
        var service = new PurchaseRequestService(dbContext);
        var approvalCandidate = await CreateSubmittedRequestAsync(service);
        var rejectionCandidate = await CreateSubmittedRequestAsync(service);
        var approverContext = CreateContext(ApproverUserId);

        var approved = await service.ApproveAsync(
            approvalCandidate.Id,
            new PurchaseRequestDecisionRequest("Approved"),
            approverContext,
            CancellationToken.None);
        var rejected = await service.RejectAsync(
            rejectionCandidate.Id,
            new PurchaseRequestDecisionRequest("Missing budget"),
            approverContext,
            CancellationToken.None);

        Assert.Equal(PurchaseRequestStatus.Approved, approved.PurchaseRequest!.Status);
        var approval = Assert.Single(approved.PurchaseRequest.Approvals);
        Assert.Equal(ApproverUserId, approval.ApproverUserId);
        Assert.Equal(ProcurementApprovalDecision.Approved, approval.Decision);

        Assert.Equal(PurchaseRequestStatus.Rejected, rejected.PurchaseRequest!.Status);
        var rejection = Assert.Single(rejected.PurchaseRequest.Approvals);
        Assert.Equal(ApproverUserId, rejection.ApproverUserId);
        Assert.Equal(ProcurementApprovalDecision.Rejected, rejection.Decision);
    }

    [Fact]
    public async Task Reads_are_scoped_to_token_business_unit()
    {
        await using var dbContext = CreateDbContext();
        dbContext.PurchaseRequests.Add(new PurchaseRequest
        {
            Id = Guid.NewGuid(),
            BusinessUnitId = OtherBusinessUnitId,
            RequesterUserId = UserId,
            RequestNumber = "PR-OTHER",
            Title = "Unrelated",
            Status = PurchaseRequestStatus.Draft
        });
        await dbContext.SaveChangesAsync();
        var service = new PurchaseRequestService(dbContext);

        var list = await service.ListAsync(CreateContext(), CancellationToken.None);
        var lookup = await service.GetAsync(
            await dbContext.PurchaseRequests.Select(request => request.Id).SingleAsync(),
            CreateContext(),
            CancellationToken.None);

        Assert.Empty(list);
        Assert.Equal(PurchaseRequestResultStatus.NotFound, lookup.Status);
    }

    [Fact]
    public async Task Sqlite_list_orders_requests_without_provider_translation_error()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var dbContext = CreateSqliteDbContext(connection);
        await dbContext.Database.EnsureCreatedAsync();
        var service = new PurchaseRequestService(dbContext);
        await service.CreateAsync(CreateRequest(), CreateContext(), CancellationToken.None);

        var list = await service.ListAsync(CreateContext(), CancellationToken.None);

        var request = Assert.Single(list);
        Assert.Equal("Laptop replacement", request.Title);
    }

    private static async Task<PurchaseRequestResponse> CreateSubmittedRequestAsync(PurchaseRequestService service)
    {
        var created = await service.CreateAsync(CreateRequest(), CreateContext(), CancellationToken.None);
        var submitted = await service.SubmitAsync(
            created.PurchaseRequest!.Id,
            CreateContext(),
            CancellationToken.None);

        return submitted.PurchaseRequest!;
    }

    private static CreatePurchaseRequestRequest CreateRequest() =>
        new(
            "Laptop replacement",
            "Procure replacement hardware.",
            [
                new CreatePurchaseRequestItemRequest(
                    "Laptop",
                    Quantity: 1,
                    UnitPrice: 1250,
                    Currency: "usd")
            ]);

    private static ProcurementAppTokenContext CreateContext(Guid? userId = null) =>
        new(
            userId ?? UserId,
            AppId,
            "procurement",
            BusinessUnitId,
            TeamIds: [],
            Permissions:
            [
                "procurement.view",
                "procurement.create_request",
                "procurement.approve_request"
            ]);

    private static ProcurementDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<ProcurementDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static ProcurementDbContext CreateSqliteDbContext(SqliteConnection connection) =>
        new(new DbContextOptionsBuilder<ProcurementDbContext>()
            .UseSqlite(connection)
            .Options);
}
