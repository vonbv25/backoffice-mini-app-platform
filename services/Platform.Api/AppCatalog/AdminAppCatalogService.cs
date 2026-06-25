using Microsoft.EntityFrameworkCore;
using Platform.Api.Apps;
using Platform.Api.Data;
using Platform.Api.Entities;

namespace Platform.Api.AppCatalog;

public sealed class AdminAppCatalogService(
    PlatformDbContext dbContext,
    AppVisibilityService appVisibilityService)
{
    public async Task<IReadOnlyCollection<AppCatalogItemResponse>?> ListAppsAsync(
        Guid? businessUnitId,
        CancellationToken cancellationToken)
    {
        if (businessUnitId is not null && !await BusinessUnitExistsAsync(businessUnitId.Value, cancellationToken))
        {
            return null;
        }

        var apps = await dbContext.AppCatalogItems
            .AsNoTracking()
            .OrderBy(app => app.Name)
            .ThenBy(app => app.Slug)
            .ToArrayAsync(cancellationToken);

        Dictionary<Guid, AppInstallation> installationsByAppId = businessUnitId is null
            ? []
            : await dbContext.AppInstallations
                .AsNoTracking()
                .Include(installation => installation.VisibilityScopes)
                .Where(installation => installation.BusinessUnitId == businessUnitId.Value)
                .ToDictionaryAsync(installation => installation.AppCatalogItemId, cancellationToken);

        var visibilityScopesByInstallationId = await ToVisibilityScopesByInstallationIdAsync(
            installationsByAppId.Values,
            cancellationToken);

        return apps
            .Select(app => ToResponse(app, businessUnitId, installationsByAppId, visibilityScopesByInstallationId))
            .ToArray();
    }

    public async Task<AppCatalogItemLookupResult> GetAppAsync(
        Guid appId,
        Guid? businessUnitId,
        CancellationToken cancellationToken)
    {
        if (businessUnitId is not null && !await BusinessUnitExistsAsync(businessUnitId.Value, cancellationToken))
        {
            return AppCatalogItemLookupResult.BusinessUnitNotFound();
        }

        var app = await dbContext.AppCatalogItems
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == appId, cancellationToken);

        return app is null
            ? AppCatalogItemLookupResult.AppNotFound()
            : AppCatalogItemLookupResult.Found(ToResponse(
                app,
                businessUnitId,
                await GetInstallationsByAppIdAsync(businessUnitId, cancellationToken),
                await GetVisibilityScopesByInstallationIdAsync(businessUnitId, cancellationToken)));
    }

    private async Task<bool> BusinessUnitExistsAsync(Guid businessUnitId, CancellationToken cancellationToken) =>
        await dbContext.BusinessUnits
            .AsNoTracking()
            .AnyAsync(item => item.Id == businessUnitId, cancellationToken);

    private async Task<Dictionary<Guid, AppInstallation>> GetInstallationsByAppIdAsync(
        Guid? businessUnitId,
        CancellationToken cancellationToken) =>
        businessUnitId is null
            ? []
            : await dbContext.AppInstallations
                .AsNoTracking()
                .Include(installation => installation.VisibilityScopes)
                .Where(installation => installation.BusinessUnitId == businessUnitId.Value)
                .ToDictionaryAsync(installation => installation.AppCatalogItemId, cancellationToken);

    private async Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<AppVisibilityScopeResponse>>>
        GetVisibilityScopesByInstallationIdAsync(
            Guid? businessUnitId,
            CancellationToken cancellationToken)
    {
        if (businessUnitId is null)
        {
            return new Dictionary<Guid, IReadOnlyCollection<AppVisibilityScopeResponse>>();
        }

        var installations = await dbContext.AppInstallations
            .AsNoTracking()
            .Include(installation => installation.VisibilityScopes)
            .Where(installation => installation.BusinessUnitId == businessUnitId.Value)
            .ToArrayAsync(cancellationToken);

        return await ToVisibilityScopesByInstallationIdAsync(installations, cancellationToken);
    }

    private async Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<AppVisibilityScopeResponse>>>
        ToVisibilityScopesByInstallationIdAsync(
            IEnumerable<AppInstallation> installations,
            CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, IReadOnlyCollection<AppVisibilityScopeResponse>>();
        foreach (var installation in installations)
        {
            result[installation.Id] = await appVisibilityService.ToResponsesAsync(
                installation.VisibilityScopes.ToArray(),
                cancellationToken);
        }

        return result;
    }

    private static AppCatalogItemResponse ToResponse(
        AppCatalogItem app,
        Guid? businessUnitId,
        IReadOnlyDictionary<Guid, AppInstallation> installationsByAppId,
        IReadOnlyDictionary<Guid, IReadOnlyCollection<AppVisibilityScopeResponse>> visibilityScopesByInstallationId)
    {
        var isInstalled = installationsByAppId.TryGetValue(app.Id, out var installation);

        return new(
            Id: app.Id,
            Slug: app.Slug,
            Name: app.Name,
            Description: app.Description,
            Publisher: app.Publisher,
            Category: app.Category,
            Version: app.Version,
            ManifestUrl: app.ManifestUrl,
            RemoteEntryUrl: app.RemoteEntryUrl,
            ModuleScope: app.ModuleScope,
            ExposedModule: app.ExposedModule,
            IsEnabled: app.IsEnabled,
            Installation: businessUnitId is null
                ? null
                : new BusinessUnitAppInstallationResponse(
                    Id: installation?.Id ?? Guid.Empty,
                    BusinessUnitId: businessUnitId.Value,
                    Status: isInstalled
                        ? AppInstallationStatuses.Installed
                        : AppInstallationStatuses.NotInstalled,
                    VisibilityScopes: installation is null
                        ? []
                        : visibilityScopesByInstallationId.GetValueOrDefault(installation.Id, [])));
    }
}
