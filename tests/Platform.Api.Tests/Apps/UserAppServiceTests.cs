using Microsoft.EntityFrameworkCore;
using Platform.Api.AppCatalog;
using Platform.Api.Apps;
using Platform.Api.Authentication;
using Platform.Api.Data;
using Platform.Api.Entities;

namespace Platform.Api.Tests.Apps;

public sealed class UserAppServiceTests
{
    private static readonly Guid UserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000001");
    private static readonly Guid DocumentAppId = Guid.Parse("07000000-0000-0000-0000-000000000002");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid TeamId = Guid.Parse("03000000-0000-0000-0000-000000000001");
    private static readonly Guid UserRoleId = Guid.Parse("05000000-0000-0000-0000-000000000002");
    private static readonly Guid AdminRoleId = Guid.Parse("05000000-0000-0000-0000-000000000001");
    private static readonly Guid InstallationId = Guid.Parse("08000000-0000-0000-0000-000000000001");
    private static readonly Guid DocumentInstallationId = Guid.Parse("08000000-0000-0000-0000-000000000002");

    [Fact]
    public async Task ListAvailableAppsAsync_includes_apps_visible_to_current_business_unit()
    {
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        dbContext.AppVisibilityScopes.Add(Scope(AppVisibilityScopeTypes.BusinessUnit, BusinessUnitId));
        await dbContext.SaveChangesAsync();

        var apps = await CreateUserAppService(dbContext).ListAvailableAppsAsync(CurrentUser(), CancellationToken.None);

        var app = Assert.Single(apps);
        Assert.Equal(AppId, app.Id);
        Assert.False(app.IsAdded);
        Assert.Equal([BusinessUnitId], app.BusinessUnitIds);
        Assert.Equal("Operations", app.Category);
        Assert.Equal(AppInstallationStatuses.Installed, app.InstallationStatus);
    }

    [Fact]
    public async Task ListAvailableAppsAsync_applies_role_visibility()
    {
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        dbContext.Roles.AddRange(
            new Role { Id = UserRoleId, Name = "User", Description = "User role" },
            new Role { Id = AdminRoleId, Name = "Admin", Description = "Admin role" });
        dbContext.AppVisibilityScopes.Add(Scope(AppVisibilityScopeTypes.Role, UserRoleId));
        await dbContext.SaveChangesAsync();

        var visibleApps = await CreateUserAppService(dbContext)
            .ListAvailableAppsAsync(CurrentUser(roles: ["User"]), CancellationToken.None);
        var hiddenApps = await CreateUserAppService(dbContext)
            .ListAvailableAppsAsync(CurrentUser(roles: ["Admin"]), CancellationToken.None);

        Assert.Single(visibleApps);
        Assert.Empty(hiddenApps);
    }

    [Fact]
    public async Task ListAvailableAppsAsync_applies_team_visibility()
    {
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        dbContext.AppVisibilityScopes.Add(Scope(AppVisibilityScopeTypes.Team, TeamId));
        await dbContext.SaveChangesAsync();

        var visibleApps = await CreateUserAppService(dbContext)
            .ListAvailableAppsAsync(CurrentUser(includeTeam: true), CancellationToken.None);
        var hiddenApps = await CreateUserAppService(dbContext)
            .ListAvailableAppsAsync(CurrentUser(includeTeam: false), CancellationToken.None);

        Assert.Single(visibleApps);
        Assert.Empty(hiddenApps);
    }

    [Fact]
    public async Task User_can_add_and_remove_visible_app_from_my_apps()
    {
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        dbContext.AppVisibilityScopes.Add(Scope(AppVisibilityScopeTypes.BusinessUnit, BusinessUnitId));
        await dbContext.SaveChangesAsync();
        var preferenceService = new UserAppPreferenceService(dbContext, new AppVisibilityService(dbContext));

        var addResult = await preferenceService.AddAsync(AppId, CurrentUser(), CancellationToken.None);
        var addedApps = await CreateUserAppService(dbContext).ListAvailableAppsAsync(CurrentUser(), CancellationToken.None);
        var removeResult = await preferenceService.RemoveAsync(AppId, CurrentUser(), CancellationToken.None);
        var availableApps = await CreateUserAppService(dbContext).ListAvailableAppsAsync(CurrentUser(), CancellationToken.None);

        Assert.Equal(UserAppPreferenceResultStatus.Updated, addResult.Status);
        Assert.True(Assert.Single(addedApps).IsAdded);
        Assert.Equal(UserAppPreferenceResultStatus.Updated, removeResult.Status);
        Assert.False(Assert.Single(availableApps).IsAdded);
    }

    [Fact]
    public async Task ListLibraryAppsAsync_only_returns_apps_added_by_current_user()
    {
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        dbContext.AppVisibilityScopes.Add(Scope(AppVisibilityScopeTypes.BusinessUnit, BusinessUnitId));
        dbContext.UserAppPreferences.Add(new UserAppPreference
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            AppCatalogItemId = AppId,
            Status = UserAppPreferenceStatuses.Added
        });
        await dbContext.SaveChangesAsync();

        var libraryApps = await CreateUserAppService(dbContext).ListLibraryAppsAsync(CurrentUser(), CancellationToken.None);

        var app = Assert.Single(libraryApps);
        Assert.Equal(AppId, app.Id);
        Assert.True(app.IsAdded);
    }

    [Fact]
    public async Task User_cannot_add_non_visible_app_to_my_apps()
    {
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        dbContext.Roles.Add(new Role { Id = AdminRoleId, Name = "Admin", Description = "Admin role" });
        dbContext.AppVisibilityScopes.Add(Scope(AppVisibilityScopeTypes.Role, AdminRoleId));
        await dbContext.SaveChangesAsync();
        var preferenceService = new UserAppPreferenceService(dbContext, new AppVisibilityService(dbContext));

        var result = await preferenceService.AddAsync(AppId, CurrentUser(roles: ["User"]), CancellationToken.None);

        Assert.Equal(UserAppPreferenceResultStatus.AppNotVisible, result.Status);
        Assert.Empty(dbContext.UserAppPreferences);
    }

    [Fact]
    public async Task User_can_add_and_remove_library_app_shortcut_without_removing_library_app()
    {
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        dbContext.AppVisibilityScopes.Add(Scope(AppVisibilityScopeTypes.BusinessUnit, BusinessUnitId));
        await dbContext.SaveChangesAsync();
        var preferenceService = new UserAppPreferenceService(dbContext, new AppVisibilityService(dbContext));
        await preferenceService.AddAsync(AppId, CurrentUser(), CancellationToken.None);

        var addShortcutResult = await preferenceService.AddShortcutAsync(AppId, CurrentUser(), CancellationToken.None);
        var shortcuts = await CreateUserAppService(dbContext).ListShortcutAppsAsync(CurrentUser(), CancellationToken.None);
        var removeShortcutResult = await preferenceService.RemoveShortcutAsync(AppId, CurrentUser(), CancellationToken.None);
        var libraryApps = await CreateUserAppService(dbContext).ListLibraryAppsAsync(CurrentUser(), CancellationToken.None);

        Assert.Equal(UserAppPreferenceResultStatus.Updated, addShortcutResult.Status);
        Assert.True(addShortcutResult.Preference!.IsShortcut);
        Assert.Equal(AppId, Assert.Single(shortcuts).Id);
        Assert.Equal(UserAppPreferenceResultStatus.Updated, removeShortcutResult.Status);
        Assert.False(removeShortcutResult.Preference!.IsShortcut);
        Assert.Equal(AppId, Assert.Single(libraryApps).Id);
    }

    [Fact]
    public async Task User_cannot_add_shortcut_for_app_not_in_library()
    {
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        dbContext.AppVisibilityScopes.Add(Scope(AppVisibilityScopeTypes.BusinessUnit, BusinessUnitId));
        await dbContext.SaveChangesAsync();
        var preferenceService = new UserAppPreferenceService(dbContext, new AppVisibilityService(dbContext));

        var result = await preferenceService.AddShortcutAsync(AppId, CurrentUser(), CancellationToken.None);

        Assert.Equal(UserAppPreferenceResultStatus.AppNotInLibrary, result.Status);
        Assert.Empty(await CreateUserAppService(dbContext).ListShortcutAppsAsync(CurrentUser(), CancellationToken.None));
    }

    [Fact]
    public async Task Removing_app_from_library_clears_shortcut_state()
    {
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        dbContext.AppVisibilityScopes.Add(Scope(AppVisibilityScopeTypes.BusinessUnit, BusinessUnitId));
        await dbContext.SaveChangesAsync();
        var preferenceService = new UserAppPreferenceService(dbContext, new AppVisibilityService(dbContext));
        await preferenceService.AddAsync(AppId, CurrentUser(), CancellationToken.None);
        await preferenceService.AddShortcutAsync(AppId, CurrentUser(), CancellationToken.None);

        var removeResult = await preferenceService.RemoveAsync(AppId, CurrentUser(), CancellationToken.None);
        var preference = await dbContext.UserAppPreferences.SingleAsync();

        Assert.Equal(UserAppPreferenceResultStatus.Updated, removeResult.Status);
        Assert.False(preference.IsShortcut);
        Assert.Null(preference.ShortcutSortOrder);
        Assert.Empty(await CreateUserAppService(dbContext).ListShortcutAppsAsync(CurrentUser(), CancellationToken.None));
    }

    [Fact]
    public async Task ListShortcutAppsAsync_returns_saved_shortcut_order()
    {
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        SeedInstalledDocumentApp(dbContext);
        dbContext.AppVisibilityScopes.AddRange(
            Scope(AppVisibilityScopeTypes.BusinessUnit, BusinessUnitId),
            Scope(AppVisibilityScopeTypes.BusinessUnit, BusinessUnitId, DocumentInstallationId));
        await dbContext.SaveChangesAsync();
        var preferenceService = new UserAppPreferenceService(dbContext, new AppVisibilityService(dbContext));
        await preferenceService.AddAsync(AppId, CurrentUser(), CancellationToken.None);
        await preferenceService.AddAsync(DocumentAppId, CurrentUser(), CancellationToken.None);
        await preferenceService.AddShortcutAsync(AppId, CurrentUser(), CancellationToken.None);
        await preferenceService.AddShortcutAsync(DocumentAppId, CurrentUser(), CancellationToken.None);

        var orderResult = await preferenceService.UpdateShortcutOrderAsync(
            [DocumentAppId, AppId],
            CurrentUser(),
            CancellationToken.None);
        var shortcuts = await CreateUserAppService(dbContext).ListShortcutAppsAsync(CurrentUser(), CancellationToken.None);

        Assert.Equal(UserAppShortcutOrderResultStatus.Updated, orderResult.Status);
        Assert.Equal([DocumentAppId, AppId], shortcuts.Select(app => app.Id));
    }

    private static UserAppService CreateUserAppService(PlatformDbContext dbContext) =>
        new(dbContext, new AppVisibilityService(dbContext));

    private static PlatformDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static CurrentUserContext CurrentUser(
        IReadOnlyCollection<string>? roles = null,
        bool includeTeam = true) =>
        new(
            UserId,
            "user@local.backoffice",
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
            Roles: roles ?? ["User"],
            Permissions: ["platform.access"]);

    private static void SeedInstalledProcurementApp(PlatformDbContext dbContext)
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
            InstalledByUserId = UserId,
            AppKey = "procurement",
            AppName = "Procurement",
            AppVersion = "1.0.0",
            LaunchUrl = "http://127.0.0.1:5174",
            Status = AppInstallationStatuses.Installed,
            InstalledAt = DateTimeOffset.UtcNow
        });
    }

    private static void SeedInstalledDocumentApp(PlatformDbContext dbContext)
    {
        dbContext.AppCatalogItems.Add(new AppCatalogItem
        {
            Id = DocumentAppId,
            Slug = "document-tracking",
            Name = "Document Tracking",
            Description = "Track backoffice documents.",
            Publisher = "Backoffice Platform",
            Category = "Operations",
            Version = "1.0.0",
            ManifestUrl = "http://localhost:54321/.well-known/miniapp-manifest.json",
            RemoteEntryUrl = "http://127.0.0.1:5175/remoteEntry.js",
            ModuleScope = "documentTracking",
            ExposedModule = "./DocumentTrackingApp",
            IsEnabled = true
        });

        dbContext.AppInstallations.Add(new AppInstallation
        {
            Id = DocumentInstallationId,
            AppCatalogItemId = DocumentAppId,
            BusinessUnitId = BusinessUnitId,
            InstalledByUserId = UserId,
            AppKey = "document-tracking",
            AppName = "Document Tracking",
            AppVersion = "1.0.0",
            LaunchUrl = "http://127.0.0.1:5175",
            Status = AppInstallationStatuses.Installed,
            InstalledAt = DateTimeOffset.UtcNow
        });
    }

    private static AppVisibilityScope Scope(
        string scopeType,
        Guid scopeId,
        Guid installationId = default) =>
        new()
        {
            Id = Guid.NewGuid(),
            AppInstallationId = installationId == default ? InstallationId : installationId,
            ScopeType = scopeType,
            ScopeId = scopeId
        };
}
