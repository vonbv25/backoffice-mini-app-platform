using Microsoft.EntityFrameworkCore;
using Platform.Api.Authentication;
using Platform.Api.Data;

namespace Platform.Api.Apps;

public sealed class UserAppService(
    PlatformDbContext dbContext,
    AppVisibilityService appVisibilityService)
{
    public async Task<IReadOnlyCollection<UserAppResponse>> ListAvailableAppsAsync(
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var visibleInstallations = await appVisibilityService
            .ListVisibleInstallationsAsync(currentUser, appId: null, cancellationToken);
        if (visibleInstallations.Count == 0)
        {
            return [];
        }

        var visibleAppIds = visibleInstallations
            .Select(installation => installation.AppCatalogItemId)
            .Distinct()
            .ToArray();
        var addedAppIds = await dbContext.UserAppPreferences
            .AsNoTracking()
            .Where(preference =>
                preference.UserId == currentUser.UserId
                && visibleAppIds.Contains(preference.AppCatalogItemId)
                && preference.Status == UserAppPreferenceStatuses.Added)
            .Select(preference => preference.AppCatalogItemId)
            .ToHashSetAsync(cancellationToken);

        return visibleInstallations
            .Select(installation => new
            {
                installation.BusinessUnitId,
                AppId = installation.AppCatalogItem!.Id,
                installation.AppCatalogItem.Slug,
                installation.AppCatalogItem.Name,
                installation.AppCatalogItem.Description,
                installation.AppCatalogItem.Category,
                installation.AppCatalogItem.Version,
                installation.AppCatalogItem.RemoteEntryUrl,
                installation.AppCatalogItem.ModuleScope,
                installation.AppCatalogItem.ExposedModule,
                InstallationStatus = installation.Status
            })
            .GroupBy(app => new
            {
                app.AppId,
                app.Slug,
                app.Name,
                app.Description,
                app.Category,
                app.Version,
                app.RemoteEntryUrl,
                app.ModuleScope,
                app.ExposedModule,
                app.InstallationStatus
            })
            .Select(group => new UserAppResponse(
                Id: group.Key.AppId,
                AppKey: group.Key.Slug,
                Name: group.Key.Name,
                Description: group.Key.Description,
                IconUrl: null,
                LaunchRoute: $"/apps/{group.Key.Slug}",
                Category: group.Key.Category,
                InstallationStatus: group.Key.InstallationStatus,
                Version: group.Key.Version,
                RemoteEntryUrl: group.Key.RemoteEntryUrl,
                ModuleScope: group.Key.ModuleScope,
                ExposedModule: group.Key.ExposedModule,
                BusinessUnitIds: group
                    .Select(app => app.BusinessUnitId)
                    .Distinct()
                    .OrderBy(businessUnitId => businessUnitId)
                    .ToArray(),
                IsAdded: addedAppIds.Contains(group.Key.AppId)))
            .OrderBy(app => app.Name)
            .ThenBy(app => app.AppKey)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<UserAppResponse>> ListLibraryAppsAsync(
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var apps = await ListAvailableAppsAsync(currentUser, cancellationToken);

        return apps
            .Where(app => app.IsAdded)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<UserAppResponse>> ListShortcutAppsAsync(
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var libraryApps = await ListLibraryAppsAsync(currentUser, cancellationToken);
        if (libraryApps.Count == 0)
        {
            return [];
        }

        var shortcutOrders = await dbContext.UserAppPreferences
            .AsNoTracking()
            .Where(preference =>
                preference.UserId == currentUser.UserId
                && preference.Status == UserAppPreferenceStatuses.Added
                && preference.IsShortcut)
            .Select(preference => new
            {
                preference.AppCatalogItemId,
                preference.ShortcutSortOrder
            })
            .ToDictionaryAsync(
                preference => preference.AppCatalogItemId,
                preference => preference.ShortcutSortOrder,
                cancellationToken);

        return libraryApps
            .Where(app => shortcutOrders.ContainsKey(app.Id))
            .OrderBy(app => shortcutOrders[app.Id] ?? int.MaxValue)
            .ThenBy(app => app.Name)
            .ThenBy(app => app.AppKey)
            .ToArray();
    }
}
