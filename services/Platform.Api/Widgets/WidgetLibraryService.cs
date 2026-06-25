using Microsoft.EntityFrameworkCore;
using Platform.Api.Apps;
using Platform.Api.Authentication;
using Platform.Api.Data;

namespace Platform.Api.Widgets;

public sealed class WidgetLibraryService(
    PlatformDbContext dbContext,
    AppVisibilityService appVisibilityService)
{
    public async Task<IReadOnlyCollection<WidgetLibraryItemResponse>> ListAsync(
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var visibleInstallations = await appVisibilityService.ListVisibleInstallationsAsync(
            currentUser,
            appId: null,
            cancellationToken);

        var visibleAppIds = visibleInstallations
            .Select(installation => installation.AppCatalogItemId)
            .Distinct()
            .ToArray();
        var platformAppIds = await dbContext.AppCatalogItems
            .AsNoTracking()
            .Where(app => app.Slug == PlatformWidgetConstants.PlatformAppKey && app.IsEnabled)
            .Select(app => app.Id)
            .ToArrayAsync(cancellationToken);
        var queryAppIds = visibleAppIds
            .Concat(platformAppIds)
            .Distinct()
            .ToArray();
        var businessUnitIds = currentUser.BusinessUnits.Select(unit => unit.Id).ToArray();
        if (queryAppIds.Length == 0)
        {
            return [];
        }

        var addedAppKeyItems = await dbContext.UserAppPreferences
            .AsNoTracking()
            .Where(preference =>
                preference.UserId == currentUser.UserId
                && visibleAppIds.Contains(preference.AppCatalogItemId)
                && preference.Status == UserAppPreferenceStatuses.Added)
            .Join(
                dbContext.AppCatalogItems.AsNoTracking(),
                preference => preference.AppCatalogItemId,
                app => app.Id,
                (preference, app) => app.Slug)
            .ToArrayAsync(cancellationToken);
        var addedAppKeys = addedAppKeyItems.ToHashSet(StringComparer.Ordinal);

        var permissionItems = await dbContext.AppPermissions
            .AsNoTracking()
            .Where(permission => queryAppIds.Contains(permission.AppCatalogItemId))
            .Select(permission => new
            {
                permission.AppCatalogItemId,
                permission.PermissionKey
            })
            .ToArrayAsync(cancellationToken);
        var permissionsByAppId = permissionItems
            .GroupBy(permission => permission.AppCatalogItemId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(permission => permission.PermissionKey)
                    .OrderBy(permission => permission, StringComparer.Ordinal)
                    .ToArray() as IReadOnlyCollection<string>);
        var allowedOriginItems = await dbContext.AppAllowedOrigins
            .AsNoTracking()
            .Where(origin => queryAppIds.Contains(origin.AppCatalogItemId))
            .Select(origin => new
            {
                origin.AppCatalogItemId,
                origin.Origin
            })
            .ToArrayAsync(cancellationToken);
        var allowedOriginsByAppId = allowedOriginItems
            .GroupBy(origin => origin.AppCatalogItemId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(origin => origin.Origin)
                    .OrderBy(origin => origin, StringComparer.Ordinal)
                    .ToArray() as IReadOnlyCollection<string>);

        var widgets = await dbContext.Widgets
            .AsNoTracking()
            .Include(widget => widget.AppCatalogItem)
            .Include(widget => widget.Dependencies)
            .Where(widget =>
                queryAppIds.Contains(widget.AppCatalogItemId)
                && widget.Status == WidgetStatuses.Active
                && widget.AppCatalogItem != null
                && widget.AppCatalogItem.IsEnabled)
            .OrderBy(widget => widget.Name)
            .ThenBy(widget => widget.WidgetKey)
            .ToArrayAsync(cancellationToken);
        var disabledWidgetRows = await dbContext.TenantWidgetAvailabilities
            .AsNoTracking()
            .Where(availability =>
                businessUnitIds.Contains(availability.BusinessUnitId)
                && !availability.IsEnabled)
            .Select(availability => new
            {
                availability.BusinessUnitId,
                availability.WidgetId
            })
            .ToArrayAsync(cancellationToken);
        var disabledByWidgetId = disabledWidgetRows
            .GroupBy(row => row.WidgetId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => row.BusinessUnitId).ToHashSet());

        return widgets
            .Where(widget =>
                !disabledByWidgetId.TryGetValue(widget.Id, out var disabledBusinessUnits)
                || businessUnitIds.Any(businessUnitId => !disabledBusinessUnits.Contains(businessUnitId)))
            .Select(widget => ToResponse(widget, permissionsByAppId, allowedOriginsByAppId))
            .Where(response =>
                response.Permissions.Contains(response.RequiredPermission, StringComparer.Ordinal)
                && (response.AppKey == PlatformWidgetConstants.PlatformAppKey
                    ? currentUser.Permissions.Contains(response.RequiredPermission, StringComparer.Ordinal)
                    : response.RequiredAppKeys.All(addedAppKeys.Contains)))
            .ToArray();
    }

    public async Task<WidgetLibraryItemResponse?> GetEligibleWidgetAsync(
        Guid widgetId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var widgets = await ListAsync(currentUser, cancellationToken);

        return widgets.SingleOrDefault(widget => widget.Id == widgetId);
    }

    public async Task<WidgetLibraryItemResponse?> GetEligibleWidgetAsync(
        Guid widgetId,
        Guid businessUnitId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        if (!await IsWidgetEnabledForBusinessUnitAsync(widgetId, businessUnitId, cancellationToken))
        {
            return null;
        }

        var widgets = await ListAsync(currentUser, cancellationToken);

        return widgets.SingleOrDefault(widget => widget.Id == widgetId);
    }

    public async Task<bool> IsWidgetEnabledForBusinessUnitAsync(
        Guid widgetId,
        Guid businessUnitId,
        CancellationToken cancellationToken)
    {
        var availability = await dbContext.TenantWidgetAvailabilities
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.BusinessUnitId == businessUnitId
                && item.WidgetId == widgetId,
                cancellationToken);

        return availability?.IsEnabled ?? true;
    }

    private static WidgetLibraryItemResponse ToResponse(
        Entities.Widget widget,
        IReadOnlyDictionary<Guid, IReadOnlyCollection<string>> permissionsByAppId,
        IReadOnlyDictionary<Guid, IReadOnlyCollection<string>> allowedOriginsByAppId)
    {
        var app = widget.AppCatalogItem!;
        var requiredAppKeys = app.Slug == PlatformWidgetConstants.PlatformAppKey
            ? []
            : widget.Dependencies.Count > 0
            ? widget.Dependencies
                .Select(dependency => dependency.RequiredAppKey)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(requiredAppKey => requiredAppKey, StringComparer.Ordinal)
                .ToArray()
            : [app.Slug];

        return new WidgetLibraryItemResponse(
            Id: widget.Id,
            WidgetKey: widget.WidgetKey,
            Name: widget.Name,
            Description: widget.Description,
            AppId: app.Id,
            AppKey: app.Slug,
            AppName: app.Name,
            AppVersion: app.Version,
            RemoteEntryUrl: widget.RemoteEntryUrl,
            ModuleScope: widget.ModuleScope,
            ExposedModule: widget.ExposedModule,
            DefaultWidth: widget.DefaultWidth,
            DefaultHeight: widget.DefaultHeight,
            RequiredPermission: widget.RequiredPermission,
            ConfigSchema: widget.ConfigSchema,
            RequiredAppKeys: requiredAppKeys,
            AllowedOrigins: allowedOriginsByAppId.GetValueOrDefault(app.Id, []),
            Permissions: permissionsByAppId.GetValueOrDefault(app.Id, []));
    }
}
