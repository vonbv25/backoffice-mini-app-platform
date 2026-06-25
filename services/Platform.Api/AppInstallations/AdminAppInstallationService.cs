using Microsoft.EntityFrameworkCore;
using Platform.Api.Apps;
using Platform.Api.AppCatalog;
using Platform.Api.AppManifests;
using Platform.Api.Authentication;
using Platform.Api.AuditLogs;
using Platform.Api.Data;
using Platform.Api.Entities;
using Platform.Api.Widgets;

namespace Platform.Api.AppInstallations;

public sealed class AdminAppInstallationService(
    PlatformDbContext dbContext,
    IAppManifestLoader manifestLoader,
    AppManifestValidator manifestValidator,
    AuditLogService auditLogService,
    AppVisibilityService appVisibilityService)
{
    public async Task<AppInstallationResult> InstallAsync(
        CreateAppInstallationRequest request,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var app = await dbContext.AppCatalogItems
            .SingleOrDefaultAsync(item => item.Id == request.AppId, cancellationToken);
        if (app is null)
        {
            return AppInstallationResult.AppNotFound();
        }

        var businessUnitExists = await dbContext.BusinessUnits
            .AnyAsync(item => item.Id == request.BusinessUnitId, cancellationToken);
        if (!businessUnitExists)
        {
            return AppInstallationResult.BusinessUnitNotFound();
        }

        var existingInstallation = await dbContext.AppInstallations
            .SingleOrDefaultAsync(installation =>
                installation.AppCatalogItemId == request.AppId
                && installation.BusinessUnitId == request.BusinessUnitId,
                cancellationToken);

        var manifestResult = await LoadAndValidateManifestAsync(app, cancellationToken);
        if (!string.IsNullOrWhiteSpace(manifestResult.LoadError))
        {
            return AppInstallationResult.ManifestLoadFailed(manifestResult.LoadError);
        }

        if (manifestResult.ValidationErrors.Count > 0)
        {
            return AppInstallationResult.ManifestInvalid(manifestResult.ValidationErrors);
        }

        var manifest = manifestResult.Manifest!;
        var launchUrl = ResolveLaunchUrl(manifest);
        var permissionKeys = NormalizePermissionKeys(manifest.Permissions!);

        if (existingInstallation is not null)
        {
            await using var existingTransaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            existingInstallation.AppKey = manifest.AppKey!;
            existingInstallation.AppName = manifest.Name!;
            existingInstallation.AppVersion = manifest.Version!;
            existingInstallation.LaunchUrl = launchUrl;
            existingInstallation.Status = AppInstallationStatuses.Installed;

            await RegisterPermissionsAsync(app, permissionKeys, cancellationToken);
            await RegisterAllowedOriginsAsync(app, manifest.AllowedOrigins!, cancellationToken);
            await EnsureBusinessUnitVisibilityScopeAsync(existingInstallation.Id, existingInstallation.BusinessUnitId, cancellationToken);
            var widgetAuditItems = await RegisterWidgetsAsync(app, manifest, cancellationToken);

            auditLogService.RecordAppWidgetsRegistered(
                actorUserId: currentUser.UserId,
                businessUnitId: request.BusinessUnitId,
                appCatalogItemId: app.Id,
                appInstallationId: existingInstallation.Id,
                appKey: manifest.AppKey!,
                widgetAuditItems,
                occurredAt: DateTimeOffset.UtcNow);

            await dbContext.SaveChangesAsync(cancellationToken);
            await existingTransaction.CommitAsync(cancellationToken);

            var existingPermissions = await GetPermissionKeysAsync(request.AppId, cancellationToken);
            var existingScopes = await GetVisibilityScopeResponsesAsync(existingInstallation.Id, cancellationToken);
            return AppInstallationResult.AlreadyInstalled(ToResponse(
                existingInstallation,
                wasCreated: false,
                existingPermissions,
                existingScopes));
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await RegisterPermissionsAsync(app, permissionKeys, cancellationToken);
        await RegisterAllowedOriginsAsync(app, manifest.AllowedOrigins!, cancellationToken);
        var registeredWidgets = await RegisterWidgetsAsync(app, manifest, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var installation = new AppInstallation
        {
            Id = Guid.NewGuid(),
            AppCatalogItemId = app.Id,
            BusinessUnitId = request.BusinessUnitId,
            InstalledByUserId = currentUser.UserId,
            AppKey = manifest.AppKey!,
            AppName = manifest.Name!,
            AppVersion = manifest.Version!,
            LaunchUrl = launchUrl,
            Status = AppInstallationStatuses.Installed,
            InstalledAt = now
        };

        dbContext.AppInstallations.Add(installation);
        dbContext.AppVisibilityScopes.Add(new AppVisibilityScope
        {
            Id = Guid.NewGuid(),
            AppInstallationId = installation.Id,
            ScopeType = AppVisibilityScopeTypes.BusinessUnit,
            ScopeId = request.BusinessUnitId
        });
        auditLogService.RecordAppInstalled(
            actorUserId: currentUser.UserId,
            businessUnitId: request.BusinessUnitId,
            appCatalogItemId: app.Id,
            appInstallationId: installation.Id,
            appKey: manifest.AppKey!,
            permissionKeys,
            occurredAt: now);
        auditLogService.RecordAppWidgetsRegistered(
            actorUserId: currentUser.UserId,
            businessUnitId: request.BusinessUnitId,
            appCatalogItemId: app.Id,
            appInstallationId: installation.Id,
            appKey: manifest.AppKey!,
            registeredWidgets,
            occurredAt: now);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var visibilityScopes = await GetVisibilityScopeResponsesAsync(installation.Id, cancellationToken);

        return AppInstallationResult.Installed(ToResponse(
            installation,
            wasCreated: true,
            permissionKeys,
            visibilityScopes));
    }

    private async Task<ManifestValidationResult> LoadAndValidateManifestAsync(
        AppCatalogItem app,
        CancellationToken cancellationToken)
    {
        var manifestLoadResult = await manifestLoader.LoadAsync(app, cancellationToken);
        if (!manifestLoadResult.IsSuccess || manifestLoadResult.Manifest is null)
        {
            return ManifestValidationResult.LoadFailed(
                manifestLoadResult.Error ?? "Manifest could not be loaded.");
        }

        var manifest = manifestLoadResult.Manifest;
        var validationErrors = manifestValidator.Validate(manifest).Errors.ToList();
        if (!string.IsNullOrWhiteSpace(manifest.AppKey)
            && !string.Equals(manifest.AppKey, app.Slug, StringComparison.Ordinal))
        {
            validationErrors.Add(new AppManifestValidationError(
                "appKey",
                $"Manifest appKey '{manifest.AppKey}' does not match catalog app slug '{app.Slug}'."));
        }

        return validationErrors.Count > 0
            ? ManifestValidationResult.Invalid(validationErrors)
            : ManifestValidationResult.Valid(manifest);
    }

    private static IReadOnlyCollection<string> NormalizePermissionKeys(IReadOnlyCollection<string> permissionKeys) =>
        permissionKeys
            .Distinct(StringComparer.Ordinal)
            .OrderBy(permission => permission, StringComparer.Ordinal)
            .ToArray();

    private static string ResolveLaunchUrl(AppManifestDto manifest)
    {
        if (Uri.TryCreate(manifest.RemoteEntryUrl, UriKind.Absolute, out var remoteEntryUri)
            && (string.Equals(remoteEntryUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                || string.Equals(remoteEntryUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            return remoteEntryUri.GetLeftPart(UriPartial.Authority);
        }

        return manifest.RemoteEntryUrl!;
    }

    private async Task RegisterPermissionsAsync(
        AppCatalogItem app,
        IReadOnlyCollection<string> permissionKeys,
        CancellationToken cancellationToken)
    {
        var existingPermissionKeys = await dbContext.AppPermissions
            .Where(permission => permission.AppCatalogItemId == app.Id)
            .Select(permission => permission.PermissionKey)
            .ToArrayAsync(cancellationToken);

        var existingPermissionKeySet = existingPermissionKeys.ToHashSet(StringComparer.Ordinal);
        foreach (var permissionKey in permissionKeys)
        {
            if (existingPermissionKeySet.Contains(permissionKey))
            {
                continue;
            }

            dbContext.AppPermissions.Add(new AppPermission
            {
                Id = Guid.NewGuid(),
                AppCatalogItemId = app.Id,
                AppKey = app.Slug,
                PermissionKey = permissionKey
            });
        }
    }

    private async Task<IReadOnlyCollection<string>> GetPermissionKeysAsync(
        Guid appId,
        CancellationToken cancellationToken) =>
        await dbContext.AppPermissions
            .AsNoTracking()
            .Where(permission => permission.AppCatalogItemId == appId)
            .OrderBy(permission => permission.PermissionKey)
            .Select(permission => permission.PermissionKey)
            .ToArrayAsync(cancellationToken);

    private async Task RegisterAllowedOriginsAsync(
        AppCatalogItem app,
        IReadOnlyCollection<string> allowedOrigins,
        CancellationToken cancellationToken)
    {
        var normalizedOrigins = allowedOrigins
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(origin => origin, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var normalizedOriginSet = normalizedOrigins.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingOrigins = await dbContext.AppAllowedOrigins
            .Where(origin => origin.AppCatalogItemId == app.Id)
            .ToArrayAsync(cancellationToken);
        var staleOrigins = existingOrigins
            .Where(origin => !normalizedOriginSet.Contains(origin.Origin))
            .ToArray();

        foreach (var staleOrigin in staleOrigins)
        {
            dbContext.AppAllowedOrigins.Remove(staleOrigin);
        }

        var existingOriginSet = existingOrigins
            .Select(origin => origin.Origin)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var origin in normalizedOrigins)
        {
            if (existingOriginSet.Contains(origin))
            {
                continue;
            }

            dbContext.AppAllowedOrigins.Add(new AppAllowedOrigin
            {
                Id = Guid.NewGuid(),
                AppCatalogItemId = app.Id,
                Origin = origin
            });
        }
    }

    private async Task EnsureBusinessUnitVisibilityScopeAsync(
        Guid installationId,
        Guid businessUnitId,
        CancellationToken cancellationToken)
    {
        var hasScope = await dbContext.AppVisibilityScopes.AnyAsync(scope =>
            scope.AppInstallationId == installationId
            && scope.ScopeType == AppVisibilityScopeTypes.BusinessUnit
            && scope.ScopeId == businessUnitId,
            cancellationToken);
        if (hasScope)
        {
            return;
        }

        dbContext.AppVisibilityScopes.Add(new AppVisibilityScope
        {
            Id = Guid.NewGuid(),
            AppInstallationId = installationId,
            ScopeType = AppVisibilityScopeTypes.BusinessUnit,
            ScopeId = businessUnitId
        });
    }

    private async Task<IReadOnlyCollection<RegisteredWidgetAuditItem>> RegisterWidgetsAsync(
        AppCatalogItem app,
        AppManifestDto manifest,
        CancellationToken cancellationToken)
    {
        var widgetKeys = manifest.Widgets!
            .Select(widget => widget.WidgetKey!)
            .ToArray();

        var existingWidgets = await dbContext.Widgets
            .Include(widget => widget.Dependencies)
            .Where(widget => widget.AppCatalogItemId == app.Id && widgetKeys.Contains(widget.WidgetKey))
            .ToDictionaryAsync(widget => widget.WidgetKey, StringComparer.Ordinal, cancellationToken);

        var registeredWidgets = new List<RegisteredWidgetAuditItem>();
        foreach (var manifestWidget in manifest.Widgets!)
        {
            var requiredAppKeys = NormalizeRequiredAppKeys(manifest.AppKey!, manifestWidget.RequiredAppKeys);
            if (!existingWidgets.TryGetValue(manifestWidget.WidgetKey!, out var widget))
            {
                widget = new Widget
                {
                    Id = Guid.NewGuid(),
                    AppCatalogItemId = app.Id,
                    WidgetKey = manifestWidget.WidgetKey!,
                    Name = manifestWidget.Name!,
                    Description = manifestWidget.Description!,
                    RemoteEntryUrl = manifestWidget.RemoteEntryUrl!,
                    ModuleScope = manifestWidget.ModuleScope!,
                    ExposedModule = manifestWidget.ExposedModule!,
                    DefaultWidth = manifestWidget.DefaultWidth!.Value,
                    DefaultHeight = manifestWidget.DefaultHeight!.Value,
                    ConfigSchema = manifestWidget.ConfigSchema!,
                    RequiredPermission = manifestWidget.RequiredPermission!,
                    Status = WidgetStatuses.Active
                };
                dbContext.Widgets.Add(widget);
            }
            else
            {
                widget.Name = manifestWidget.Name!;
                widget.Description = manifestWidget.Description!;
                widget.RemoteEntryUrl = manifestWidget.RemoteEntryUrl!;
                widget.ModuleScope = manifestWidget.ModuleScope!;
                widget.ExposedModule = manifestWidget.ExposedModule!;
                widget.DefaultWidth = manifestWidget.DefaultWidth!.Value;
                widget.DefaultHeight = manifestWidget.DefaultHeight!.Value;
                widget.ConfigSchema = manifestWidget.ConfigSchema!;
                widget.RequiredPermission = manifestWidget.RequiredPermission!;
                widget.Status = WidgetStatuses.Active;
            }

            SyncWidgetDependencies(widget, requiredAppKeys);
            registeredWidgets.Add(new RegisteredWidgetAuditItem(
                widget.WidgetKey,
                requiredAppKeys));
        }

        return registeredWidgets;
    }

    private void SyncWidgetDependencies(
        Widget widget,
        IReadOnlyCollection<string> requiredAppKeys)
    {
        var requiredAppKeySet = requiredAppKeys.ToHashSet(StringComparer.Ordinal);
        var staleDependencies = widget.Dependencies
            .Where(dependency => !requiredAppKeySet.Contains(dependency.RequiredAppKey))
            .ToArray();

        foreach (var staleDependency in staleDependencies)
        {
            dbContext.WidgetAppDependencies.Remove(staleDependency);
        }

        var existingAppKeys = widget.Dependencies
            .Select(dependency => dependency.RequiredAppKey)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var requiredAppKey in requiredAppKeys)
        {
            if (existingAppKeys.Contains(requiredAppKey))
            {
                continue;
            }

            dbContext.WidgetAppDependencies.Add(new WidgetAppDependency
            {
                Id = Guid.NewGuid(),
                WidgetId = widget.Id,
                RequiredAppKey = requiredAppKey
            });
        }
    }

    private static IReadOnlyCollection<string> NormalizeRequiredAppKeys(
        string appKey,
        IReadOnlyCollection<string>? requiredAppKeys)
    {
        var appKeys = requiredAppKeys is { Count: > 0 }
            ? requiredAppKeys
            : [appKey];

        return appKeys
            .Distinct(StringComparer.Ordinal)
            .OrderBy(requiredAppKey => requiredAppKey, StringComparer.Ordinal)
            .ToArray();
    }

    private async Task<IReadOnlyCollection<AppVisibilityScopeResponse>> GetVisibilityScopeResponsesAsync(
        Guid installationId,
        CancellationToken cancellationToken)
    {
        var scopes = await dbContext.AppVisibilityScopes
            .AsNoTracking()
            .Where(scope => scope.AppInstallationId == installationId)
            .ToArrayAsync(cancellationToken);

        return await appVisibilityService.ToResponsesAsync(scopes, cancellationToken);
    }

    private static AppInstallationResponse ToResponse(
        AppInstallation installation,
        bool wasCreated,
        IReadOnlyCollection<string> permissions,
        IReadOnlyCollection<AppVisibilityScopeResponse> visibilityScopes) =>
        new(
            Id: installation.Id,
            AppId: installation.AppCatalogItemId,
            BusinessUnitId: installation.BusinessUnitId,
            AppKey: installation.AppKey,
            AppName: installation.AppName,
            AppVersion: installation.AppVersion,
            Status: installation.Status,
            WasCreated: wasCreated,
            InstalledAt: installation.InstalledAt,
            Permissions: permissions,
            VisibilityScopes: visibilityScopes);

    private sealed record ManifestValidationResult(
        AppManifestDto? Manifest,
        string? LoadError,
        IReadOnlyCollection<AppManifestValidationError> ValidationErrors)
    {
        public static ManifestValidationResult Valid(AppManifestDto manifest) =>
            new(manifest, null, []);

        public static ManifestValidationResult LoadFailed(string error) =>
            new(null, error, []);

        public static ManifestValidationResult Invalid(IReadOnlyCollection<AppManifestValidationError> errors) =>
            new(null, null, errors);
    }
}
