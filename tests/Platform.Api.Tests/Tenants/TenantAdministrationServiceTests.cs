using Microsoft.EntityFrameworkCore;
using Platform.Api.AppCatalog;
using Platform.Api.Authentication;
using Platform.Api.Authorization;
using Platform.Api.Data;
using Platform.Api.Entities;
using Platform.Api.Tenants;
using Platform.Api.Widgets;

namespace Platform.Api.Tests.Tenants;

public sealed class TenantAdministrationServiceTests
{
    private static readonly Guid UserId = Guid.Parse("01000000-0000-0000-0000-000000000001");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherBusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000002");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000001");
    private static readonly Guid WidgetId = Guid.Parse("09000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task PlatformAdminCanListAllTenants()
    {
        await using var dbContext = CreateDbContext();
        SeedBusinessUnits(dbContext);

        var service = new TenantAdministrationService(dbContext);
        var result = await service.ListManageableTenantsAsync(AdminUser(), CancellationToken.None);

        Assert.Equal(TenantOperationStatus.Success, result.Status);
        Assert.Equal(2, result.Value!.Count);
    }

    [Fact]
    public async Task TenantAdminCanListOnlyAssignedTenant()
    {
        await using var dbContext = CreateDbContext();
        SeedBusinessUnits(dbContext);

        var service = new TenantAdministrationService(dbContext);
        var result = await service.ListManageableTenantsAsync(TenantAdminUser(), CancellationToken.None);

        Assert.Equal(TenantOperationStatus.Success, result.Status);
        var tenant = Assert.Single(result.Value!);
        Assert.Equal(BusinessUnitId, tenant.Id);
    }

    [Fact]
    public async Task TenantAdminCannotManageUnassignedTenant()
    {
        await using var dbContext = CreateDbContext();
        SeedBusinessUnits(dbContext);

        var service = new TenantAdministrationService(dbContext);
        var result = await service.GetBrandingAsync(
            OtherBusinessUnitId,
            TenantAdminUser(),
            CancellationToken.None);

        Assert.Equal(TenantOperationStatus.Forbidden, result.Status);
    }

    [Fact]
    public async Task DisableWidgetRemovesTenantWorkspacePlacements()
    {
        await using var dbContext = CreateDbContext();
        SeedBusinessUnits(dbContext);
        SeedWidgetPlacement(dbContext);

        var service = new TenantAdministrationService(dbContext);
        var result = await service.UpdateWidgetAvailabilityAsync(
            BusinessUnitId,
            WidgetId,
            new UpdateTenantAvailabilityRequest(IsEnabled: false),
            AdminUser(),
            CancellationToken.None);

        Assert.Equal(TenantOperationStatus.Success, result.Status);
        Assert.False(result.Value!.IsEnabledForTenant);
        Assert.Empty(dbContext.WorkspaceWidgets);
    }

    [Fact]
    public async Task BrandingValidationRejectsInvalidColorsAndUrls()
    {
        await using var dbContext = CreateDbContext();
        SeedBusinessUnits(dbContext);

        var service = new TenantAdministrationService(dbContext);
        var result = await service.UpdateBrandingAsync(
            BusinessUnitId,
            new TenantBrandingSettingsRequest(
                DisplayNameOverride: "Corporate",
                LogoUrl: "javascript:alert(1)",
                BackgroundImageUrl: null,
                BackgroundColor: "blue",
                PrimaryColor: "#174ea6",
                AccentColor: null,
                SurfaceColor: null),
            AdminUser(),
            CancellationToken.None);

        Assert.Equal(TenantOperationStatus.Invalid, result.Status);
        Assert.Contains("logoUrl", result.Errors!.Keys);
        Assert.Contains("backgroundColor", result.Errors.Keys);
    }

    [Fact]
    public async Task BrandingValidationAcceptsSupportedImageDataUrls()
    {
        await using var dbContext = CreateDbContext();
        SeedBusinessUnits(dbContext);

        var dataUrl = "data:image/png;base64,iVBORw0KGgo=";
        var service = new TenantAdministrationService(dbContext);
        var result = await service.UpdateBrandingAsync(
            BusinessUnitId,
            new TenantBrandingSettingsRequest(
                DisplayNameOverride: "Corporate",
                LogoUrl: dataUrl,
                BackgroundImageUrl: dataUrl,
                BackgroundColor: "#f4f7fb",
                PrimaryColor: "#174ea6",
                AccentColor: "#0f766e",
                SurfaceColor: "#ffffff"),
            AdminUser(),
            CancellationToken.None);

        Assert.Equal(TenantOperationStatus.Success, result.Status);
        Assert.Equal(dataUrl, result.Value!.LogoUrl);
        Assert.Equal(dataUrl, result.Value.BackgroundImageUrl);
    }

    [Fact]
    public async Task BrandingValidationRejectsNonImageDataUrls()
    {
        await using var dbContext = CreateDbContext();
        SeedBusinessUnits(dbContext);

        var service = new TenantAdministrationService(dbContext);
        var result = await service.UpdateBrandingAsync(
            BusinessUnitId,
            new TenantBrandingSettingsRequest(
                DisplayNameOverride: "Corporate",
                LogoUrl: "data:text/html;base64,PGgxPk5vdCBhbiBpbWFnZTwvaDE+",
                BackgroundImageUrl: null,
                BackgroundColor: "#f4f7fb",
                PrimaryColor: "#174ea6",
                AccentColor: null,
                SurfaceColor: null),
            AdminUser(),
            CancellationToken.None);

        Assert.Equal(TenantOperationStatus.Invalid, result.Status);
        Assert.Contains("logoUrl", result.Errors!.Keys);
    }

    [Fact]
    public async Task BrandingValidationRejectsOversizedImageDataUrls()
    {
        await using var dbContext = CreateDbContext();
        SeedBusinessUnits(dbContext);

        var oversizedDataUrl = $"data:image/png;base64,{new string('A', 750_001)}";
        var service = new TenantAdministrationService(dbContext);
        var result = await service.UpdateBrandingAsync(
            BusinessUnitId,
            new TenantBrandingSettingsRequest(
                DisplayNameOverride: "Corporate",
                LogoUrl: oversizedDataUrl,
                BackgroundImageUrl: null,
                BackgroundColor: "#f4f7fb",
                PrimaryColor: "#174ea6",
                AccentColor: null,
                SurfaceColor: null),
            AdminUser(),
            CancellationToken.None);

        Assert.Equal(TenantOperationStatus.Invalid, result.Status);
        Assert.Contains("logoUrl", result.Errors!.Keys);
    }

    private static PlatformDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static CurrentUserContext AdminUser() =>
        new(
            UserId,
            "admin@local.backoffice",
            "Local Admin",
            [new BusinessUnitContext(BusinessUnitId, "CORP", "Corporate Services")],
            [],
            [],
            [PlatformRoles.Admin],
            [PlatformPermissions.AccessPlatform, PlatformPermissions.AdministerPlatform, PlatformPermissions.ManageTenant]);

    private static CurrentUserContext TenantAdminUser() =>
        new(
            UserId,
            "tenant.admin@local.backoffice",
            "Tenant Admin",
            [new BusinessUnitContext(BusinessUnitId, "CORP", "Corporate Services")],
            [],
            [BusinessUnitId],
            [PlatformRoles.TenantAdmin],
            [PlatformPermissions.AccessPlatform, PlatformPermissions.ManageTenant]);

    private static void SeedBusinessUnits(PlatformDbContext dbContext)
    {
        dbContext.BusinessUnits.AddRange(
            new BusinessUnit
            {
                Id = BusinessUnitId,
                Code = "CORP",
                Name = "Corporate Services"
            },
            new BusinessUnit
            {
                Id = OtherBusinessUnitId,
                Code = "FIELD",
                Name = "Field Operations"
            });
        dbContext.SaveChanges();
    }

    private static void SeedWidgetPlacement(PlatformDbContext dbContext)
    {
        dbContext.Users.Add(new User
        {
            Id = UserId,
            Email = "admin@local.backoffice",
            DisplayName = "Local Admin",
            IsAdmin = true
        });
        dbContext.AppCatalogItems.Add(new AppCatalogItem
        {
            Id = AppId,
            Slug = "procurement",
            Name = "Procurement",
            Description = "Procurement",
            Publisher = "Backoffice Platform",
            Category = "Operations",
            Version = "1.0.0",
            ManifestUrl = "http://localhost/manifest.json",
            RemoteEntryUrl = "http://localhost/remoteEntry.js",
            ModuleScope = "procurement",
            ExposedModule = "./App",
            IsEnabled = true
        });
        dbContext.AppInstallations.Add(new AppInstallation
        {
            Id = Guid.NewGuid(),
            AppCatalogItemId = AppId,
            BusinessUnitId = BusinessUnitId,
            InstalledByUserId = UserId,
            AppKey = "procurement",
            AppName = "Procurement",
            AppVersion = "1.0.0",
            LaunchUrl = "http://localhost",
            Status = AppInstallationStatuses.Installed,
            InstalledAt = DateTimeOffset.UtcNow
        });
        dbContext.Widgets.Add(new Widget
        {
            Id = WidgetId,
            AppCatalogItemId = AppId,
            WidgetKey = "procurement-request-status",
            Name = "Request Status",
            Description = "Counts requests",
            RemoteEntryUrl = "http://localhost/remoteEntry.js",
            ModuleScope = "procurement",
            ExposedModule = "./widgets/RequestStatus",
            DefaultWidth = 4,
            DefaultHeight = 3,
            ConfigSchema = "{}",
            RequiredPermission = "procurement.view",
            Status = WidgetStatuses.Active
        });
        var workspace = new Workspace
        {
            Id = Guid.NewGuid(),
            OwnerUserId = UserId,
            BusinessUnitId = BusinessUnitId,
            Name = "Home"
        };
        dbContext.Workspaces.Add(workspace);
        dbContext.WorkspaceWidgets.Add(new WorkspaceWidget
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspace.Id,
            WidgetId = WidgetId,
            X = 0,
            Y = 0,
            Width = 4,
            Height = 3,
            ConfigJson = "{}"
        });
        dbContext.SaveChanges();
    }
}
