using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Procurement.Api.Entities;

namespace Procurement.Api.Data;

public static class ProcurementDatabaseExtensions
{
    private static readonly Guid AdminUserId = Guid.Parse("01000000-0000-0000-0000-000000000001");
    private static readonly Guid RegularUserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");

    public static async Task MigrateProcurementDatabaseAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() && !app.Environment.IsPoc())
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProcurementDbContext>();
        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("ProcurementDatabase");

        if (dbContext.Database.IsSqlite())
        {
            await dbContext.Database.EnsureCreatedAsync();
        }
        else if (dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync();
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync();
        }

        await SeedDevelopmentDataAsync(dbContext);

        logger.LogInformation("Procurement database schema and seed data are up to date.");
    }

    private static async Task SeedDevelopmentDataAsync(ProcurementDbContext dbContext)
    {
        if (await dbContext.PurchaseRequests.AnyAsync())
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;

        dbContext.PurchaseRequests.AddRange(
            CreateSeedRequest(
                "PR-20260501-0001",
                "Branch onboarding supplies",
                "Workspace equipment for new operations seats.",
                PurchaseRequestStatus.Submitted,
                RegularUserId,
                now.AddDays(-6),
                1850),
            CreateSeedRequest(
                "PR-20260502-0002",
                "Document archive boxes",
                "Audit archive storage for branch compliance files.",
                PurchaseRequestStatus.Approved,
                AdminUserId,
                now.AddDays(-18),
                640,
                AdminUserId,
                "Approved for May archive sweep."),
            CreateSeedRequest(
                "PR-20260503-0003",
                "Remittance callback monitor",
                "Temporary tooling for failed callback investigation.",
                PurchaseRequestStatus.Draft,
                RegularUserId,
                now.AddDays(-1),
                1200),
            CreateSeedRequest(
                "PR-20260504-0004",
                "Compliance review subscription",
                "Reviewer seat for regulatory circular monitoring.",
                PurchaseRequestStatus.Rejected,
                AdminUserId,
                now.AddDays(-28),
                2300,
                RegularUserId,
                "Rejected pending vendor due diligence."),
            CreateSeedRequest(
                "PR-20260505-0005",
                "Settlement ops checklist printing",
                "Controlled forms for settlement exception handling.",
                PurchaseRequestStatus.Submitted,
                RegularUserId,
                now.AddDays(-3),
                420));

        await dbContext.SaveChangesAsync();
    }

    private static PurchaseRequest CreateSeedRequest(
        string requestNumber,
        string title,
        string description,
        string status,
        Guid requesterUserId,
        DateTimeOffset createdAt,
        decimal itemValue,
        Guid? approverUserId = null,
        string? decisionComments = null)
    {
        var request = new PurchaseRequest
        {
            Id = Guid.NewGuid(),
            BusinessUnitId = BusinessUnitId,
            RequesterUserId = requesterUserId,
            RequestNumber = requestNumber,
            Title = title,
            Description = description,
            Status = status,
            SubmittedAt = status == PurchaseRequestStatus.Draft ? null : createdAt.AddHours(4)
        };

        request.Items.Add(new PurchaseRequestItem
        {
            Id = Guid.NewGuid(),
            Description = title,
            Quantity = 1,
            UnitPrice = itemValue,
            Currency = "USD"
        });

        if (approverUserId.HasValue)
        {
            request.Approvals.Add(new ProcurementApproval
            {
                Id = Guid.NewGuid(),
                ApproverUserId = approverUserId.Value,
                Decision = status,
                Comments = decisionComments,
                DecidedAt = createdAt.AddDays(1)
            });
        }

        return request;
    }

    private static bool IsPoc(this IHostEnvironment environment) =>
        string.Equals(environment.EnvironmentName, "Poc", StringComparison.OrdinalIgnoreCase);

    private static bool IsSqlite(this DatabaseFacade database) =>
        string.Equals(database.ProviderName, "Microsoft.EntityFrameworkCore.Sqlite", StringComparison.Ordinal);
}
