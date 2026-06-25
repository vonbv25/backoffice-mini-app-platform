using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Platform.Api.AppCatalog;
using Platform.Api.Apps;
using Platform.Api.Authentication;
using Platform.Api.AuditLogs;
using Platform.Api.Data;
using Platform.Api.Entities;
using Platform.Api.Widgets;
using Platform.Api.Workspaces;

namespace Platform.Api.Tests.Workspaces;

public sealed class WorkspaceServiceTests
{
    private static readonly Guid OwnerUserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid SharedUserId = Guid.Parse("01000000-0000-0000-0000-000000000003");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000001");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid TeamId = Guid.Parse("03000000-0000-0000-0000-000000000001");
    private static readonly Guid InstallationId = Guid.Parse("08000000-0000-0000-0000-000000000001");
    private static readonly Guid WidgetId = Guid.Parse("09000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task User_can_create_workspace_and_add_available_widget()
    {
        await using var dbContext = CreateDbContext();
        SeedAvailableProcurementWidget(dbContext, addToMyApps: true);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var created = await service.CreateAsync(
            new CreateWorkspaceRequest("Procurement Board", BusinessUnitId),
            CurrentUser(OwnerUserId),
            CancellationToken.None);
        var added = await service.AddWidgetAsync(
            created.Workspace!.Id,
            new AddWorkspaceWidgetRequest(WidgetId, 0, 0, 4, 3, null),
            CurrentUser(OwnerUserId),
            CancellationToken.None);

        Assert.Equal(WorkspaceResultStatus.Success, created.Status);
        Assert.Equal(WorkspaceResultStatus.Success, added.Status);
        Assert.Equal("pending-approvals", added.Widget!.WidgetKey);
        Assert.Single((await service.GetAsync(created.Workspace.Id, CurrentUser(OwnerUserId), CancellationToken.None)).Workspace!.Widgets);
    }

    [Fact]
    public async Task Sqlite_user_can_list_workspace_and_add_available_widget()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var dbContext = CreateSqliteDbContext(connection);
        await dbContext.Database.EnsureCreatedAsync();
        SeedSqlitePrincipals(dbContext);
        SeedAvailableProcurementWidget(dbContext, addToMyApps: true);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var created = await service.CreateAsync(
            new CreateWorkspaceRequest("SQLite Procurement Board", BusinessUnitId),
            CurrentUser(OwnerUserId),
            CancellationToken.None);
        var added = await service.AddWidgetAsync(
            created.Workspace!.Id,
            new AddWorkspaceWidgetRequest(WidgetId, 0, 0, 4, 3, null),
            CurrentUser(OwnerUserId),
            CancellationToken.None);
        var listed = await service.ListAsync(CurrentUser(OwnerUserId), CancellationToken.None);

        Assert.Equal(WorkspaceResultStatus.Success, created.Status);
        Assert.Equal(WorkspaceResultStatus.Success, added.Status);
        var workspace = Assert.Single(listed.Workspaces!);
        Assert.Equal(created.Workspace.Id, workspace.Id);
        Assert.Single(workspace.Widgets);
    }

    [Fact]
    public async Task AddWidgetAsync_rejects_widget_when_required_app_is_not_in_my_apps()
    {
        await using var dbContext = CreateDbContext();
        SeedAvailableProcurementWidget(dbContext, addToMyApps: false);
        dbContext.Workspaces.Add(new Workspace
        {
            Id = Guid.Parse("10000000-0000-0000-0000-000000000001"),
            OwnerUserId = OwnerUserId,
            BusinessUnitId = BusinessUnitId,
            Name = "Procurement Board"
        });
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var result = await service.AddWidgetAsync(
            Guid.Parse("10000000-0000-0000-0000-000000000001"),
            new AddWorkspaceWidgetRequest(WidgetId, 0, 0, 4, 3, null),
            CurrentUser(OwnerUserId),
            CancellationToken.None);

        Assert.Equal(WorkspaceResultStatus.WidgetUnavailable, result.Status);
        Assert.Empty(dbContext.WorkspaceWidgets);
    }

    [Fact]
    public async Task Shared_team_user_can_edit_when_share_grants_edit_access()
    {
        await using var dbContext = CreateDbContext();
        SeedAvailableProcurementWidget(dbContext, addToMyApps: true);
        var workspaceId = Guid.Parse("10000000-0000-0000-0000-000000000001");
        dbContext.Workspaces.Add(new Workspace
        {
            Id = workspaceId,
            OwnerUserId = OwnerUserId,
            BusinessUnitId = BusinessUnitId,
            Name = "Shared Board"
        });
        dbContext.WorkspaceShares.Add(new WorkspaceShare
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            TargetType = WorkspaceShareTargetTypes.Team,
            TargetId = TeamId,
            AccessLevel = WorkspaceAccessLevels.Edit
        });
        dbContext.UserAppPreferences.Add(new UserAppPreference
        {
            Id = Guid.NewGuid(),
            UserId = SharedUserId,
            AppCatalogItemId = AppId,
            Status = UserAppPreferenceStatuses.Added
        });
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var result = await service.AddWidgetAsync(
            workspaceId,
            new AddWorkspaceWidgetRequest(WidgetId, 0, 0, 4, 3, null),
            CurrentUser(SharedUserId, includeTeam: true),
            CancellationToken.None);

        Assert.Equal(WorkspaceResultStatus.Success, result.Status);
    }

    [Fact]
    public async Task Owner_can_share_workspace_and_audit_record_is_written()
    {
        await using var dbContext = CreateDbContext();
        SeedWorkspaceTargets(dbContext);
        var workspaceId = Guid.Parse("10000000-0000-0000-0000-000000000001");
        dbContext.Workspaces.Add(new Workspace
        {
            Id = workspaceId,
            OwnerUserId = OwnerUserId,
            BusinessUnitId = BusinessUnitId,
            Name = "Shared Board"
        });
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var result = await service.ShareAsync(
            workspaceId,
            new ShareWorkspaceRequest(WorkspaceShareTargetTypes.Team, TeamId, WorkspaceAccessLevels.Edit),
            CurrentUser(OwnerUserId),
            CancellationToken.None);

        Assert.Equal(WorkspaceResultStatus.Success, result.Status);
        var share = Assert.Single(result.Workspace!.Shares);
        Assert.Equal("Operations", share.TargetName);
        Assert.Equal(WorkspaceAccessLevels.Edit, share.AccessLevel);
        var auditLog = Assert.Single(dbContext.AuditLogs);
        Assert.Equal(AuditLogService.WorkspaceSharedEventType, auditLog.EventType);
    }

    [Fact]
    public async Task User_can_set_accessible_workspace_as_home()
    {
        await using var dbContext = CreateDbContext();
        var workspaceId = Guid.Parse("10000000-0000-0000-0000-000000000001");
        dbContext.Workspaces.Add(new Workspace
        {
            Id = workspaceId,
            OwnerUserId = OwnerUserId,
            BusinessUnitId = BusinessUnitId,
            Name = "Home Board"
        });
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var setHome = await service.SetHomeAsync(workspaceId, CurrentUser(OwnerUserId), CancellationToken.None);
        var listed = await service.ListAsync(CurrentUser(OwnerUserId), CancellationToken.None);

        Assert.Equal(WorkspaceResultStatus.Success, setHome.Status);
        Assert.True(setHome.Workspace!.IsHome);
        Assert.True(Assert.Single(listed.Workspaces!).IsHome);
    }

    private static WorkspaceService CreateService(PlatformDbContext dbContext) =>
        new(
            dbContext,
            new WidgetLibraryService(dbContext, new AppVisibilityService(dbContext)),
            new AuditLogService(dbContext));

    private static PlatformDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static PlatformDbContext CreateSqliteDbContext(SqliteConnection connection) =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseSqlite(connection)
            .Options);

    private static CurrentUserContext CurrentUser(Guid userId, bool includeTeam = false) =>
        new(
            userId,
            $"{userId}@local.backoffice",
            "Local User",
            BusinessUnits:
            [
                new BusinessUnitContext(BusinessUnitId, "CORP", "Corporate Services")
            ],
            Teams: includeTeam
                ?
                [
                    new TeamContext(TeamId, "Operations", BusinessUnitId, "CORP", "Corporate Services")
                ]
                : [],
            Roles: ["User"],
            Permissions: ["platform.access"]);

    private static void SeedAvailableProcurementWidget(PlatformDbContext dbContext, bool addToMyApps)
    {
        dbContext.AppCatalogItems.Add(new AppCatalogItem
        {
            Id = AppId,
            Slug = "procurement",
            Name = "Procurement",
            Description = "Manage purchase requests.",
            Publisher = "Backoffice Platform",
            Category = "Operations",
            Version = "1.0.0",
            ManifestUrl = "http://localhost:54319/.well-known/miniapp-manifest.json",
            RemoteEntryUrl = "http://127.0.0.1:5174/remoteEntry.js",
            ModuleScope = "procurement",
            ExposedModule = "./App",
            IsEnabled = true
        });
        dbContext.AppInstallations.Add(new AppInstallation
        {
            Id = InstallationId,
            AppCatalogItemId = AppId,
            BusinessUnitId = BusinessUnitId,
            InstalledByUserId = OwnerUserId,
            AppKey = "procurement",
            AppName = "Procurement",
            AppVersion = "1.0.0",
            LaunchUrl = "http://127.0.0.1:5174",
            Status = AppInstallationStatuses.Installed,
            InstalledAt = DateTimeOffset.UtcNow
        });
        dbContext.AppVisibilityScopes.Add(new AppVisibilityScope
        {
            Id = Guid.NewGuid(),
            AppInstallationId = InstallationId,
            ScopeType = AppVisibilityScopeTypes.BusinessUnit,
            ScopeId = BusinessUnitId
        });
        dbContext.AppAllowedOrigins.Add(new AppAllowedOrigin
        {
            Id = Guid.NewGuid(),
            AppCatalogItemId = AppId,
            Origin = "http://127.0.0.1:5174"
        });
        dbContext.AppPermissions.Add(new AppPermission
        {
            Id = Guid.NewGuid(),
            AppCatalogItemId = AppId,
            AppKey = "procurement",
            PermissionKey = "procurement.approve_request"
        });
        dbContext.Widgets.Add(new Widget
        {
            Id = WidgetId,
            AppCatalogItemId = AppId,
            WidgetKey = "pending-approvals",
            Name = "Pending approvals",
            Description = "Purchase requests waiting for approval.",
            RemoteEntryUrl = "http://127.0.0.1:5174/remoteEntry.js",
            ModuleScope = "procurement",
            ExposedModule = "./widgets/PendingApprovals",
            DefaultWidth = 4,
            DefaultHeight = 3,
            ConfigSchema = "{}",
            RequiredPermission = "procurement.approve_request",
            Status = WidgetStatuses.Active
        });
        dbContext.WidgetAppDependencies.Add(new WidgetAppDependency
        {
            Id = Guid.NewGuid(),
            WidgetId = WidgetId,
            RequiredAppKey = "procurement"
        });

        if (addToMyApps)
        {
            dbContext.UserAppPreferences.Add(new UserAppPreference
            {
                Id = Guid.NewGuid(),
                UserId = OwnerUserId,
                AppCatalogItemId = AppId,
                Status = UserAppPreferenceStatuses.Added
            });
        }
    }

    private static void SeedWorkspaceTargets(PlatformDbContext dbContext)
    {
        dbContext.BusinessUnits.Add(new BusinessUnit
        {
            Id = BusinessUnitId,
            Code = "CORP",
            Name = "Corporate Services"
        });
        dbContext.Teams.Add(new Team
        {
            Id = TeamId,
            BusinessUnitId = BusinessUnitId,
            Name = "Operations"
        });
    }

    private static void SeedSqlitePrincipals(PlatformDbContext dbContext)
    {
        dbContext.Users.Add(new User
        {
            Id = OwnerUserId,
            Email = "owner@local.backoffice",
            DisplayName = "Owner User"
        });
        dbContext.BusinessUnits.Add(new BusinessUnit
        {
            Id = BusinessUnitId,
            Code = "CORP",
            Name = "Corporate Services"
        });
    }
}
