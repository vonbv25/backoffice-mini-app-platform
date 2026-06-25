using Microsoft.EntityFrameworkCore;
using Platform.Api.AppCatalog;
using Platform.Api.Apps;
using Platform.Api.Authentication;
using Platform.Api.Authorization;
using Platform.Api.Data;
using Platform.Api.Entities;
using Platform.Api.Widgets;

namespace Platform.Api.Tests.Widgets;

public sealed class WidgetLibraryServiceTests
{
    private static readonly Guid UserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000001");
    private static readonly Guid FinanceAppId = Guid.Parse("07000000-0000-0000-0000-000000000002");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid InstallationId = Guid.Parse("08000000-0000-0000-0000-000000000001");
    private static readonly Guid WidgetId = Guid.Parse("09000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task ListAsync_hides_widgets_until_required_app_is_added_to_my_apps()
    {
        await using var dbContext = CreateDbContext();
        SeedProcurementWidget(dbContext);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var hidden = await service.ListAsync(CurrentUser(), CancellationToken.None);
        dbContext.UserAppPreferences.Add(new UserAppPreference
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            AppCatalogItemId = AppId,
            Status = UserAppPreferenceStatuses.Added
        });
        await dbContext.SaveChangesAsync();
        var visible = await service.ListAsync(CurrentUser(), CancellationToken.None);

        Assert.Empty(hidden);
        var widget = Assert.Single(visible);
        Assert.Equal("pending-approvals", widget.WidgetKey);
        Assert.Equal(["procurement"], widget.RequiredAppKeys);
        Assert.Equal(["http://127.0.0.1:5174"], widget.AllowedOrigins);
    }

    [Fact]
    public async Task ListAsync_requires_all_cross_app_dependencies_to_be_added()
    {
        await using var dbContext = CreateDbContext();
        SeedProcurementWidget(dbContext, requiredAppKeys: ["finance", "procurement"]);
        SeedFinanceApp(dbContext);
        dbContext.UserAppPreferences.Add(new UserAppPreference
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            AppCatalogItemId = AppId,
            Status = UserAppPreferenceStatuses.Added
        });
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var hidden = await service.ListAsync(CurrentUser(), CancellationToken.None);
        dbContext.UserAppPreferences.Add(new UserAppPreference
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            AppCatalogItemId = FinanceAppId,
            Status = UserAppPreferenceStatuses.Added
        });
        await dbContext.SaveChangesAsync();
        var visible = await service.ListAsync(CurrentUser(), CancellationToken.None);

        Assert.Empty(hidden);
        Assert.Single(visible);
    }

    [Fact]
    public async Task ListAsync_returns_platform_widgets_without_my_apps_dependency()
    {
        await using var dbContext = CreateDbContext();
        SeedPlatformWidgets(dbContext);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var widgets = await service.ListAsync(CurrentUser(), CancellationToken.None);

        Assert.Equal(4, widgets.Count);
        Assert.All(widgets, widget =>
        {
            Assert.Equal(PlatformWidgetConstants.PlatformAppKey, widget.AppKey);
            Assert.Empty(widget.RequiredAppKeys);
        });
        Assert.Contains(widgets, widget => widget.WidgetKey == PlatformWidgetConstants.PlatformInsightsWidgetKey);
        Assert.Contains(widgets, widget => widget.WidgetKey == PlatformWidgetConstants.PlatformNotificationsWidgetKey);
        Assert.Contains(widgets, widget => widget.WidgetKey == PlatformWidgetConstants.PlatformRecentActivityWidgetKey);
        Assert.Contains(widgets, widget => widget.WidgetKey == PlatformWidgetConstants.PlatformWorkspaceShortcutsWidgetKey);
    }

    private static WidgetLibraryService CreateService(PlatformDbContext dbContext) =>
        new(dbContext, new AppVisibilityService(dbContext));

    private static PlatformDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static CurrentUserContext CurrentUser() =>
        new(
            UserId,
            "user@local.backoffice",
            "Local User",
            BusinessUnits:
            [
                new BusinessUnitContext(BusinessUnitId, "CORP", "Corporate Services")
            ],
            Teams: [],
            Roles: ["User"],
            Permissions: ["platform.access"]);

    private static void SeedProcurementWidget(
        PlatformDbContext dbContext,
        IReadOnlyCollection<string>? requiredAppKeys = null)
    {
        dbContext.AppCatalogItems.Add(App(AppId, "procurement", "Procurement"));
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

        foreach (var requiredAppKey in requiredAppKeys ?? ["procurement"])
        {
            dbContext.WidgetAppDependencies.Add(new WidgetAppDependency
            {
                Id = Guid.NewGuid(),
                WidgetId = WidgetId,
                RequiredAppKey = requiredAppKey
            });
        }
    }

    private static void SeedFinanceApp(PlatformDbContext dbContext)
    {
        var financeInstallationId = Guid.Parse("08000000-0000-0000-0000-000000000002");
        dbContext.AppCatalogItems.Add(App(FinanceAppId, "finance", "Finance"));
        dbContext.AppInstallations.Add(new AppInstallation
        {
            Id = financeInstallationId,
            AppCatalogItemId = FinanceAppId,
            BusinessUnitId = BusinessUnitId,
            InstalledByUserId = UserId,
            AppKey = "finance",
            AppName = "Finance",
            AppVersion = "1.0.0",
            LaunchUrl = "http://127.0.0.1:5176",
            Status = AppInstallationStatuses.Installed,
            InstalledAt = DateTimeOffset.UtcNow
        });
        dbContext.AppVisibilityScopes.Add(new AppVisibilityScope
        {
            Id = Guid.NewGuid(),
            AppInstallationId = financeInstallationId,
            ScopeType = AppVisibilityScopeTypes.BusinessUnit,
            ScopeId = BusinessUnitId
        });
    }

    private static void SeedPlatformWidgets(PlatformDbContext dbContext)
    {
        dbContext.AppCatalogItems.Add(new AppCatalogItem
        {
            Id = PlatformWidgetConstants.PlatformAppId,
            Slug = PlatformWidgetConstants.PlatformAppKey,
            Name = "Platform",
            Description = "Platform widgets.",
            Publisher = "Backoffice Platform",
            Category = "Platform",
            Version = "1.0.0",
            ManifestUrl = "platform://local/manifest",
            RemoteEntryUrl = PlatformWidgetConstants.PlatformInsightsRemoteEntryUrl,
            ModuleScope = PlatformWidgetConstants.PlatformInsightsModuleScope,
            ExposedModule = "./App",
            IsEnabled = true
        });
        dbContext.AppPermissions.Add(new AppPermission
        {
            Id = Guid.NewGuid(),
            AppCatalogItemId = PlatformWidgetConstants.PlatformAppId,
            AppKey = PlatformWidgetConstants.PlatformAppKey,
            PermissionKey = PlatformPermissions.AccessPlatform
        });
        dbContext.Widgets.AddRange(
            PlatformWidget(
                PlatformWidgetConstants.PlatformInsightsWidgetId,
                PlatformWidgetConstants.PlatformInsightsWidgetKey,
                "Insights",
                PlatformWidgetConstants.PlatformInsightsExposedModule),
            PlatformWidget(
                PlatformWidgetConstants.PlatformNotificationsWidgetId,
                PlatformWidgetConstants.PlatformNotificationsWidgetKey,
                "Notifications",
                PlatformWidgetConstants.PlatformNotificationsExposedModule),
            PlatformWidget(
                PlatformWidgetConstants.PlatformRecentActivityWidgetId,
                PlatformWidgetConstants.PlatformRecentActivityWidgetKey,
                "Recent Activity",
                PlatformWidgetConstants.PlatformRecentActivityExposedModule),
            PlatformWidget(
                PlatformWidgetConstants.PlatformWorkspaceShortcutsWidgetId,
                PlatformWidgetConstants.PlatformWorkspaceShortcutsWidgetKey,
                "Workspace Shortcuts",
                PlatformWidgetConstants.PlatformWorkspaceShortcutsExposedModule));
    }

    private static Widget PlatformWidget(
        Guid id,
        string widgetKey,
        string name,
        string exposedModule) =>
        new()
        {
            Id = id,
            AppCatalogItemId = PlatformWidgetConstants.PlatformAppId,
            WidgetKey = widgetKey,
            Name = name,
            Description = $"{name} platform widget.",
            RemoteEntryUrl = PlatformWidgetConstants.PlatformInsightsRemoteEntryUrl,
            ModuleScope = PlatformWidgetConstants.PlatformInsightsModuleScope,
            ExposedModule = exposedModule,
            DefaultWidth = 4,
            DefaultHeight = 3,
            ConfigSchema = "{}",
            RequiredPermission = PlatformPermissions.AccessPlatform,
            Status = WidgetStatuses.Active
        };

    private static AppCatalogItem App(Guid id, string slug, string name) =>
        new()
        {
            Id = id,
            Slug = slug,
            Name = name,
            Description = $"{name} app.",
            Publisher = "Backoffice Platform",
            Category = "Operations",
            Version = "1.0.0",
            ManifestUrl = $"http://localhost/{slug}/manifest.json",
            RemoteEntryUrl = $"http://127.0.0.1:5174/{slug}/remoteEntry.js",
            ModuleScope = slug,
            ExposedModule = "./App",
            IsEnabled = true
        };
}
