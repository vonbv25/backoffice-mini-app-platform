using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Platform.Api.Authentication;
using Platform.Api.Authorization;
using Platform.Api.Data;
using Platform.Api.Operations;

namespace Platform.Api.Tests.Operations;

public sealed class OperationsServiceTests
{
    private static readonly Guid AdminUserId = Guid.Parse("01000000-0000-0000-0000-000000000001");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid TeamId = Guid.Parse("03000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Overview_returns_fintech_operations_metrics_for_current_user()
    {
        await using var dbContext = CreateDbContext();
        await InvokeSeedAsync(dbContext);

        var service = new OperationsService(dbContext);
        var overview = await service.GetOverviewAsync(CreateAdminContext(), CancellationToken.None);

        Assert.NotNull(overview);
        Assert.Equal(BusinessUnitId, overview!.BusinessUnitId);
        Assert.Contains(overview.Metrics, metric => metric.Key == "pending-approvals" && metric.Value > 0);
        Assert.Contains(overview.Metrics, metric => metric.Key == "document-sla-risk" && metric.Value > 0);
        Assert.Contains(overview.Tasks, task => task.SubjectId == "DOC-2026-0007");
        Assert.Contains(overview.ModuleHealth, module => module.ModuleKey == "document-tracking");
        Assert.Contains(overview.OrganizationUnits, unit => unit.Code == "COMP");
    }

    [Fact]
    public async Task Tenant_workflow_list_is_scoped_to_admin_or_assigned_tenant_admin()
    {
        await using var dbContext = CreateDbContext();
        await InvokeSeedAsync(dbContext);

        var service = new OperationsService(dbContext);
        var adminResult = await service.ListWorkflowDefinitionsAsync(
            BusinessUnitId,
            CreateAdminContext(),
            CancellationToken.None);
        var regularResult = await service.ListWorkflowDefinitionsAsync(
            BusinessUnitId,
            new CurrentUserContext(
                Guid.NewGuid(),
                "unassigned@local.backoffice",
                "Unassigned User",
                [new BusinessUnitContext(BusinessUnitId, "CORP", "Corporate Services")],
                [],
                [],
                [PlatformRoles.User],
                [PlatformPermissions.AccessPlatform]),
            CancellationToken.None);

        Assert.Equal(OperationsResultStatus.Success, adminResult.Status);
        Assert.Contains(adminResult.Value!, workflow => workflow.WorkflowKey == "document-maker-checker");
        Assert.Equal(OperationsResultStatus.Forbidden, regularResult.Status);
    }

    private static CurrentUserContext CreateAdminContext() =>
        new(
            AdminUserId,
            "admin@local.backoffice",
            "Local Admin",
            [new BusinessUnitContext(BusinessUnitId, "CORP", "Corporate Services")],
            [new TeamContext(TeamId, "Operations", BusinessUnitId, "CORP", "Corporate Services")],
            [BusinessUnitId],
            [PlatformRoles.Admin, PlatformRoles.User],
            [PlatformPermissions.AdministerPlatform, PlatformPermissions.AccessPlatform, PlatformPermissions.ManageTenant]);

    private static PlatformDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static async Task InvokeSeedAsync(PlatformDbContext dbContext)
    {
        var method = typeof(PlatformDevelopmentSeeder).GetMethod(
            "SeedAsync",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        var task = Assert.IsAssignableFrom<Task>(method!.Invoke(
            null,
            [dbContext, NullLogger.Instance]));

        await task;
    }
}
