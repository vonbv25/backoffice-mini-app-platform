using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Platform.Api.AppCatalog;
using Platform.Api.AppInstallations;
using Platform.Api.AppManifests;
using Platform.Api.Apps;
using Platform.Api.Authentication;
using Platform.Api.AuditLogs;
using Platform.Api.Data;
using Platform.Api.Entities;

namespace Platform.Api.Tests.AppInstallations;

public sealed class AdminAppInstallationServiceTests
{
    private static readonly Guid UserId = Guid.Parse("01000000-0000-0000-0000-000000000001");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000001");
    private static readonly Guid InstallationId = Guid.Parse("08000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task InstallAsync_registers_widgets_dependencies_and_audit_metadata()
    {
        await using var dbContext = CreateDbContext();
        SeedCatalog(dbContext);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext, ProcurementManifest(
            myPurchaseRequestsRequiredAppKeys: ["procurement", "finance"]));

        var result = await service.InstallAsync(
            new CreateAppInstallationRequest(AppId, BusinessUnitId),
            CurrentUser(),
            CancellationToken.None);

        Assert.Equal(AppInstallationResultStatus.Installed, result.Status);

        var widgets = await dbContext.Widgets
            .Include(widget => widget.Dependencies)
            .OrderBy(widget => widget.WidgetKey)
            .ToArrayAsync();
        Assert.Equal(2, widgets.Length);

        var myRequests = widgets.Single(widget => widget.WidgetKey == "my-purchase-requests");
        Assert.Equal(["finance", "procurement"], myRequests.Dependencies
            .Select(dependency => dependency.RequiredAppKey)
            .Order(StringComparer.Ordinal));

        var pendingApprovals = widgets.Single(widget => widget.WidgetKey == "pending-approvals");
        Assert.Equal("procurement", Assert.Single(pendingApprovals.Dependencies).RequiredAppKey);

        var auditLog = await dbContext.AuditLogs.SingleAsync(log =>
            log.EventType == AuditLogService.AppWidgetsRegisteredEventType);
        Assert.Contains("pending-approvals", auditLog.DetailsJson, StringComparison.Ordinal);
        Assert.Contains("my-purchase-requests", auditLog.DetailsJson, StringComparison.Ordinal);
        Assert.Contains("finance", auditLog.DetailsJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InstallAsync_duplicate_install_is_idempotent_for_widgets_and_dependencies()
    {
        await using var dbContext = CreateDbContext();
        SeedCatalog(dbContext);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext, ProcurementManifest(
            myPurchaseRequestsRequiredAppKeys: ["procurement", "finance"]));
        var request = new CreateAppInstallationRequest(AppId, BusinessUnitId);

        await service.InstallAsync(request, CurrentUser(), CancellationToken.None);
        var result = await service.InstallAsync(request, CurrentUser(), CancellationToken.None);

        Assert.Equal(AppInstallationResultStatus.AlreadyInstalled, result.Status);
        Assert.Equal(2, await dbContext.Widgets.CountAsync());
        Assert.Equal(3, await dbContext.WidgetAppDependencies.CountAsync());
    }

    [Fact]
    public async Task InstallAsync_existing_install_repairs_missing_widget_registration()
    {
        await using var dbContext = CreateDbContext();
        SeedCatalog(dbContext);
        SeedExistingInstallation(dbContext);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext, ProcurementManifest());

        var result = await service.InstallAsync(
            new CreateAppInstallationRequest(AppId, BusinessUnitId),
            CurrentUser(),
            CancellationToken.None);

        Assert.Equal(AppInstallationResultStatus.AlreadyInstalled, result.Status);
        Assert.Equal(2, await dbContext.Widgets.CountAsync());
        Assert.Equal(2, await dbContext.WidgetAppDependencies.CountAsync());
        Assert.Contains(dbContext.AuditLogs, log =>
            log.EventType == AuditLogService.AppWidgetsRegisteredEventType);
    }

    private static AdminAppInstallationService CreateService(
        PlatformDbContext dbContext,
        AppManifestDto manifest) =>
        new(
            dbContext,
            new StaticManifestLoader(manifest),
            new AppManifestValidator(),
            new AuditLogService(dbContext),
            new AppVisibilityService(dbContext));

    private static PlatformDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options);

    private static CurrentUserContext CurrentUser() =>
        new(
            UserId,
            "admin@local.backoffice",
            "Local Admin",
            BusinessUnits:
            [
                new BusinessUnitContext(BusinessUnitId, "CORP", "Corporate Services")
            ],
            Teams: [],
            Roles: ["Admin"],
            Permissions: ["platform.admin"]);

    private static void SeedCatalog(PlatformDbContext dbContext)
    {
        dbContext.BusinessUnits.Add(new BusinessUnit
        {
            Id = BusinessUnitId,
            Code = "CORP",
            Name = "Corporate Services"
        });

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
    }

    private static void SeedExistingInstallation(PlatformDbContext dbContext)
    {
        dbContext.AppInstallations.Add(new AppInstallation
        {
            Id = InstallationId,
            AppCatalogItemId = AppId,
            BusinessUnitId = BusinessUnitId,
            InstalledByUserId = UserId,
            AppKey = "procurement",
            AppName = "Procurement",
            AppVersion = "1.0.0",
            LaunchUrl = "http://127.0.0.1:5174",
            Status = AppInstallationStatuses.Installed,
            InstalledAt = DateTimeOffset.UtcNow
        });
    }

    private static AppManifestDto ProcurementManifest(
        IReadOnlyCollection<string>? myPurchaseRequestsRequiredAppKeys = null) =>
        new(
            AppKey: "procurement",
            Name: "Procurement",
            Version: "1.0.0",
            Description: "Manage purchase requests, approvals, and procurement work queues.",
            RemoteEntryUrl: "http://127.0.0.1:5174/remoteEntry.js",
            ModuleScope: "procurement",
            ExposedModule: "./App",
            AllowedOrigins: ["http://127.0.0.1:5174"],
            Permissions:
            [
                "procurement.view",
                "procurement.create_request",
                "procurement.approve_request"
            ],
            Widgets:
            [
                Widget(
                    WidgetKey: "pending-approvals",
                    Name: "Pending approvals",
                    Description: "Purchase requests waiting for approval.",
                    ExposedModule: "./widgets/PendingApprovals",
                    RequiredPermission: "procurement.approve_request"),
                Widget(
                    WidgetKey: "my-purchase-requests",
                    Name: "My purchase requests",
                    Description: "Purchase requests created by the current user.",
                    ExposedModule: "./widgets/MyPurchaseRequests",
                    RequiredPermission: "procurement.view",
                    RequiredAppKeys: myPurchaseRequestsRequiredAppKeys)
            ]);

    private static AppManifestWidgetDto Widget(
        string WidgetKey,
        string Name,
        string Description,
        string ExposedModule,
        string RequiredPermission,
        IReadOnlyCollection<string>? RequiredAppKeys = null) =>
        new(
            WidgetKey,
            Name,
            Description,
            "http://127.0.0.1:5174/remoteEntry.js",
            "procurement",
            ExposedModule,
            4,
            3,
            RequiredPermission,
            "{}",
            RequiredAppKeys);

    private sealed class StaticManifestLoader(AppManifestDto manifest) : IAppManifestLoader
    {
        public Task<AppManifestLoadResult> LoadAsync(
            AppCatalogItem app,
            CancellationToken cancellationToken) =>
            Task.FromResult(AppManifestLoadResult.Success(manifest));
    }
}
