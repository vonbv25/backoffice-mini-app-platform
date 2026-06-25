using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Platform.Api.AppCatalog;
using Platform.Api.Apps;
using Platform.Api.Authentication;
using Platform.Api.Authorization;
using Platform.Api.Data;
using Platform.Api.Entities;
using Platform.Api.Widgets;

namespace Platform.Api.Tenants;

public sealed partial class TenantAdministrationService(PlatformDbContext dbContext)
{
    private const int MaximumImageDataUrlLength = 750_000;

    public async Task<TenantOperationResult<IReadOnlyCollection<TenantSummaryResponse>>> ListManageableTenantsAsync(
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        if (!CanManageAnyTenant(currentUser))
        {
            return TenantOperationResult<IReadOnlyCollection<TenantSummaryResponse>>.Forbidden();
        }

        var query = dbContext.BusinessUnits.AsNoTracking();
        if (!currentUser.IsInRole(PlatformRoles.Admin))
        {
            var tenantIds = currentUser.TenantAdminBusinessUnitIds.ToArray();
            query = query.Where(unit => tenantIds.Contains(unit.Id));
        }

        var tenants = await query
            .OrderBy(unit => unit.Name)
            .ThenBy(unit => unit.Code)
            .Select(unit => new TenantSummaryResponse(
                unit.Id,
                unit.Code,
                unit.Name,
                CanManage: true))
            .ToArrayAsync(cancellationToken);

        return TenantOperationResult<IReadOnlyCollection<TenantSummaryResponse>>.Success(tenants);
    }

    public async Task<TenantOperationResult<IReadOnlyCollection<TenantAppAvailabilityResponse>>> ListAppsAsync(
        Guid businessUnitId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var access = await AuthorizeTenantAsync(businessUnitId, currentUser, cancellationToken);
        if (access != TenantOperationStatus.Success)
        {
            return new TenantOperationResult<IReadOnlyCollection<TenantAppAvailabilityResponse>>(access);
        }

        var apps = await dbContext.AppCatalogItems
            .AsNoTracking()
            .Include(app => app.Installations.Where(installation => installation.BusinessUnitId == businessUnitId))
            .OrderBy(app => app.Name)
            .ThenBy(app => app.Slug)
            .ToArrayAsync(cancellationToken);

        return TenantOperationResult<IReadOnlyCollection<TenantAppAvailabilityResponse>>.Success(
            apps.Select(app =>
            {
                var installation = app.Installations.SingleOrDefault();
                return new TenantAppAvailabilityResponse(
                    AppId: app.Id,
                    AppKey: app.Slug,
                    Name: app.Name,
                    Description: app.Description,
                    Category: app.Category,
                    Version: app.Version,
                    IsCatalogEnabled: app.IsEnabled,
                    InstallationId: installation?.Id,
                    Status: installation?.Status ?? AppInstallationStatuses.NotInstalled,
                    IsInstalled: installation is not null,
                    IsEnabledForTenant: installation?.Status == AppInstallationStatuses.Installed);
            }).ToArray());
    }

    public async Task<TenantOperationResult<TenantAppAvailabilityResponse>> UpdateAppAvailabilityAsync(
        Guid businessUnitId,
        Guid appId,
        UpdateTenantAvailabilityRequest request,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var access = await AuthorizeTenantAsync(businessUnitId, currentUser, cancellationToken);
        if (access != TenantOperationStatus.Success)
        {
            return new TenantOperationResult<TenantAppAvailabilityResponse>(access);
        }

        var app = await dbContext.AppCatalogItems
            .Include(item => item.Installations.Where(installation => installation.BusinessUnitId == businessUnitId))
            .SingleOrDefaultAsync(item => item.Id == appId, cancellationToken);
        if (app is null)
        {
            return TenantOperationResult<TenantAppAvailabilityResponse>.AppNotFound();
        }

        var installation = app.Installations.SingleOrDefault();
        if (installation is null)
        {
            return request.IsEnabled
                ? TenantOperationResult<TenantAppAvailabilityResponse>.AppNotInstalled()
                : TenantOperationResult<TenantAppAvailabilityResponse>.Success(ToTenantAppResponse(app, null));
        }

        installation.Status = request.IsEnabled
            ? AppInstallationStatuses.Installed
            : AppInstallationStatuses.Disabled;

        if (request.IsEnabled)
        {
            var hasBusinessUnitScope = await dbContext.AppVisibilityScopes.AnyAsync(scope =>
                scope.AppInstallationId == installation.Id
                && scope.ScopeType == AppVisibilityScopeTypes.BusinessUnit
                && scope.ScopeId == businessUnitId,
                cancellationToken);
            if (!hasBusinessUnitScope)
            {
                dbContext.AppVisibilityScopes.Add(new AppVisibilityScope
                {
                    Id = Guid.NewGuid(),
                    AppInstallationId = installation.Id,
                    ScopeType = AppVisibilityScopeTypes.BusinessUnit,
                    ScopeId = businessUnitId
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return TenantOperationResult<TenantAppAvailabilityResponse>.Success(ToTenantAppResponse(app, installation));
    }

    public async Task<TenantOperationResult<IReadOnlyCollection<TenantWidgetAvailabilityResponse>>> ListWidgetsAsync(
        Guid businessUnitId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var access = await AuthorizeTenantAsync(businessUnitId, currentUser, cancellationToken);
        if (access != TenantOperationStatus.Success)
        {
            return new TenantOperationResult<IReadOnlyCollection<TenantWidgetAvailabilityResponse>>(access);
        }

        var installedAppIds = await dbContext.AppInstallations
            .AsNoTracking()
            .Where(installation => installation.BusinessUnitId == businessUnitId)
            .Select(installation => installation.AppCatalogItemId)
            .ToArrayAsync(cancellationToken);
        var platformAppIds = await dbContext.AppCatalogItems
            .AsNoTracking()
            .Where(app => app.Slug == PlatformWidgetConstants.PlatformAppKey)
            .Select(app => app.Id)
            .ToArrayAsync(cancellationToken);
        var appIds = installedAppIds.Concat(platformAppIds).Distinct().ToArray();

        var availabilityRows = await dbContext.TenantWidgetAvailabilities
            .AsNoTracking()
            .Where(availability => availability.BusinessUnitId == businessUnitId)
            .ToDictionaryAsync(availability => availability.WidgetId, cancellationToken);

        var widgets = await dbContext.Widgets
            .AsNoTracking()
            .Include(widget => widget.AppCatalogItem)
            .Where(widget =>
                appIds.Contains(widget.AppCatalogItemId)
                && widget.Status == WidgetStatuses.Active
                && widget.AppCatalogItem != null
                && widget.AppCatalogItem.IsEnabled)
            .OrderBy(widget => widget.AppCatalogItem!.Name)
            .ThenBy(widget => widget.Name)
            .ToArrayAsync(cancellationToken);

        return TenantOperationResult<IReadOnlyCollection<TenantWidgetAvailabilityResponse>>.Success(
            widgets.Select(widget => ToTenantWidgetResponse(
                widget,
                availabilityRows.TryGetValue(widget.Id, out var availability) ? availability.IsEnabled : true))
            .ToArray());
    }

    public async Task<TenantOperationResult<TenantWidgetAvailabilityResponse>> UpdateWidgetAvailabilityAsync(
        Guid businessUnitId,
        Guid widgetId,
        UpdateTenantAvailabilityRequest request,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var access = await AuthorizeTenantAsync(businessUnitId, currentUser, cancellationToken);
        if (access != TenantOperationStatus.Success)
        {
            return new TenantOperationResult<TenantWidgetAvailabilityResponse>(access);
        }

        var widget = await dbContext.Widgets
            .Include(item => item.AppCatalogItem)
            .SingleOrDefaultAsync(item => item.Id == widgetId, cancellationToken);
        if (widget is null)
        {
            return TenantOperationResult<TenantWidgetAvailabilityResponse>.WidgetNotFound();
        }

        var isPlatformWidget = widget.AppCatalogItem?.Slug == PlatformWidgetConstants.PlatformAppKey;
        var isInstalledForTenant = isPlatformWidget
            || await dbContext.AppInstallations.AnyAsync(installation =>
                installation.BusinessUnitId == businessUnitId
                && installation.AppCatalogItemId == widget.AppCatalogItemId,
                cancellationToken);
        if (!isInstalledForTenant)
        {
            return TenantOperationResult<TenantWidgetAvailabilityResponse>.WidgetNotFound();
        }

        var availability = await dbContext.TenantWidgetAvailabilities
            .SingleOrDefaultAsync(item =>
                item.BusinessUnitId == businessUnitId && item.WidgetId == widgetId,
                cancellationToken);
        if (availability is null)
        {
            availability = new TenantWidgetAvailability
            {
                Id = Guid.NewGuid(),
                BusinessUnitId = businessUnitId,
                WidgetId = widgetId
            };
            dbContext.TenantWidgetAvailabilities.Add(availability);
        }

        availability.IsEnabled = request.IsEnabled;

        if (!request.IsEnabled)
        {
            var placements = await dbContext.WorkspaceWidgets
                .Include(item => item.Workspace)
                .Where(item => item.WidgetId == widgetId && item.Workspace != null && item.Workspace.BusinessUnitId == businessUnitId)
                .ToArrayAsync(cancellationToken);
            dbContext.WorkspaceWidgets.RemoveRange(placements);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return TenantOperationResult<TenantWidgetAvailabilityResponse>.Success(ToTenantWidgetResponse(widget, availability.IsEnabled));
    }

    public async Task<TenantOperationResult<TenantBrandingSettingsResponse>> GetBrandingAsync(
        Guid businessUnitId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var access = await AuthorizeTenantAsync(businessUnitId, currentUser, cancellationToken);
        if (access != TenantOperationStatus.Success)
        {
            return new TenantOperationResult<TenantBrandingSettingsResponse>(access);
        }

        var businessUnit = await dbContext.BusinessUnits
            .AsNoTracking()
            .SingleOrDefaultAsync(unit => unit.Id == businessUnitId, cancellationToken);
        if (businessUnit is null)
        {
            return TenantOperationResult<TenantBrandingSettingsResponse>.BusinessUnitNotFound();
        }

        var settings = await dbContext.TenantBrandingSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.BusinessUnitId == businessUnitId, cancellationToken);

        return TenantOperationResult<TenantBrandingSettingsResponse>.Success(ToBrandingResponse(businessUnit, settings));
    }

    public async Task<TenantOperationResult<TenantBrandingSettingsResponse>> UpdateBrandingAsync(
        Guid businessUnitId,
        TenantBrandingSettingsRequest request,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var access = await AuthorizeTenantAsync(businessUnitId, currentUser, cancellationToken);
        if (access != TenantOperationStatus.Success)
        {
            return new TenantOperationResult<TenantBrandingSettingsResponse>(access);
        }

        var errors = ValidateBranding(request);
        if (errors.Count > 0)
        {
            return TenantOperationResult<TenantBrandingSettingsResponse>.Invalid(errors);
        }

        var businessUnit = await dbContext.BusinessUnits.SingleOrDefaultAsync(unit => unit.Id == businessUnitId, cancellationToken);
        if (businessUnit is null)
        {
            return TenantOperationResult<TenantBrandingSettingsResponse>.BusinessUnitNotFound();
        }

        var settings = await dbContext.TenantBrandingSettings
            .SingleOrDefaultAsync(item => item.BusinessUnitId == businessUnitId, cancellationToken);
        if (settings is null)
        {
            settings = new TenantBrandingSettings
            {
                Id = Guid.NewGuid(),
                BusinessUnitId = businessUnitId
            };
            dbContext.TenantBrandingSettings.Add(settings);
        }

        settings.DisplayNameOverride = TrimOrNull(request.DisplayNameOverride);
        settings.LogoUrl = TrimOrNull(request.LogoUrl);
        settings.BackgroundImageUrl = TrimOrNull(request.BackgroundImageUrl);
        settings.BackgroundColor = NormalizeHexColor(request.BackgroundColor);
        settings.PrimaryColor = NormalizeHexColor(request.PrimaryColor);
        settings.AccentColor = NormalizeHexColor(request.AccentColor);
        settings.SurfaceColor = NormalizeHexColor(request.SurfaceColor);

        await dbContext.SaveChangesAsync(cancellationToken);

        return TenantOperationResult<TenantBrandingSettingsResponse>.Success(ToBrandingResponse(businessUnit, settings));
    }

    public async Task<TenantOperationResult<TenantAnnouncementResponse>> GetAnnouncementAsync(
        Guid businessUnitId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var access = await AuthorizeTenantAsync(businessUnitId, currentUser, cancellationToken);
        if (access != TenantOperationStatus.Success)
        {
            return new TenantOperationResult<TenantAnnouncementResponse>(access);
        }

        var businessUnitExists = await dbContext.BusinessUnits.AnyAsync(unit => unit.Id == businessUnitId, cancellationToken);
        if (!businessUnitExists)
        {
            return TenantOperationResult<TenantAnnouncementResponse>.BusinessUnitNotFound();
        }

        var announcement = await dbContext.TenantAnnouncements
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.BusinessUnitId == businessUnitId, cancellationToken);

        return TenantOperationResult<TenantAnnouncementResponse>.Success(ToAnnouncementResponse(businessUnitId, announcement));
    }

    public async Task<TenantOperationResult<TenantAnnouncementResponse>> UpdateAnnouncementAsync(
        Guid businessUnitId,
        TenantAnnouncementRequest request,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var access = await AuthorizeTenantAsync(businessUnitId, currentUser, cancellationToken);
        if (access != TenantOperationStatus.Success)
        {
            return new TenantOperationResult<TenantAnnouncementResponse>(access);
        }

        var errors = ValidateAnnouncement(request);
        if (errors.Count > 0)
        {
            return TenantOperationResult<TenantAnnouncementResponse>.Invalid(errors);
        }

        var businessUnitExists = await dbContext.BusinessUnits.AnyAsync(unit => unit.Id == businessUnitId, cancellationToken);
        if (!businessUnitExists)
        {
            return TenantOperationResult<TenantAnnouncementResponse>.BusinessUnitNotFound();
        }

        var announcement = await dbContext.TenantAnnouncements
            .SingleOrDefaultAsync(item => item.BusinessUnitId == businessUnitId, cancellationToken);
        if (announcement is null)
        {
            announcement = new TenantAnnouncement
            {
                Id = Guid.NewGuid(),
                BusinessUnitId = businessUnitId,
                Title = string.Empty,
                Message = string.Empty,
                Tone = "info"
            };
            dbContext.TenantAnnouncements.Add(announcement);
        }

        announcement.Title = request.Title!.Trim();
        announcement.Message = request.Message!.Trim();
        announcement.Tone = request.Tone!.Trim().ToLowerInvariant();
        announcement.IsEnabled = request.IsEnabled;
        announcement.StartsAt = request.StartsAt;
        announcement.EndsAt = request.EndsAt;
        announcement.IsDismissible = request.IsDismissible;

        await dbContext.SaveChangesAsync(cancellationToken);

        return TenantOperationResult<TenantAnnouncementResponse>.Success(ToAnnouncementResponse(businessUnitId, announcement));
    }

    public async Task<TenantShellSettingsResponse> GetShellSettingsAsync(
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var businessUnitId = currentUser.BusinessUnits.FirstOrDefault()?.Id;
        if (businessUnitId is null)
        {
            return new TenantShellSettingsResponse(null, null);
        }

        var businessUnit = await dbContext.BusinessUnits
            .AsNoTracking()
            .SingleOrDefaultAsync(unit => unit.Id == businessUnitId.Value, cancellationToken);
        if (businessUnit is null)
        {
            return new TenantShellSettingsResponse(null, null);
        }

        var branding = await dbContext.TenantBrandingSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.BusinessUnitId == businessUnitId.Value, cancellationToken);
        var announcement = await dbContext.TenantAnnouncements
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.BusinessUnitId == businessUnitId.Value, cancellationToken);

        return new TenantShellSettingsResponse(
            ToBrandingResponse(businessUnit, branding),
            IsAnnouncementActive(announcement, DateTimeOffset.UtcNow)
                ? ToAnnouncementResponse(businessUnitId.Value, announcement)
                : null);
    }

    private async Task<TenantOperationStatus> AuthorizeTenantAsync(
        Guid businessUnitId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.BusinessUnits
            .AsNoTracking()
            .AnyAsync(unit => unit.Id == businessUnitId, cancellationToken);
        if (!exists)
        {
            return TenantOperationStatus.BusinessUnitNotFound;
        }

        if (currentUser.IsInRole(PlatformRoles.Admin))
        {
            return TenantOperationStatus.Success;
        }

        return currentUser.Permissions.Contains(PlatformPermissions.ManageTenant, StringComparer.Ordinal)
            && currentUser.TenantAdminBusinessUnitIds.Contains(businessUnitId)
                ? TenantOperationStatus.Success
                : TenantOperationStatus.Forbidden;
    }

    private static bool CanManageAnyTenant(CurrentUserContext currentUser) =>
        currentUser.IsInRole(PlatformRoles.Admin)
        || (currentUser.Permissions.Contains(PlatformPermissions.ManageTenant, StringComparer.Ordinal)
            && currentUser.TenantAdminBusinessUnitIds.Count > 0);

    private static TenantAppAvailabilityResponse ToTenantAppResponse(AppCatalogItem app, AppInstallation? installation) =>
        new(
            AppId: app.Id,
            AppKey: app.Slug,
            Name: app.Name,
            Description: app.Description,
            Category: app.Category,
            Version: app.Version,
            IsCatalogEnabled: app.IsEnabled,
            InstallationId: installation?.Id,
            Status: installation?.Status ?? AppInstallationStatuses.NotInstalled,
            IsInstalled: installation is not null,
            IsEnabledForTenant: installation?.Status == AppInstallationStatuses.Installed);

    private static TenantWidgetAvailabilityResponse ToTenantWidgetResponse(Widget widget, bool isEnabled) =>
        new(
            WidgetId: widget.Id,
            WidgetKey: widget.WidgetKey,
            Name: widget.Name,
            Description: widget.Description,
            AppId: widget.AppCatalogItemId,
            AppKey: widget.AppCatalogItem?.Slug ?? string.Empty,
            AppName: widget.AppCatalogItem?.Name ?? "Unknown app",
            IsEnabledForTenant: isEnabled);

    private static TenantBrandingSettingsResponse ToBrandingResponse(
        BusinessUnit businessUnit,
        TenantBrandingSettings? settings) =>
        new(
            BusinessUnitId: businessUnit.Id,
            BusinessUnitName: businessUnit.Name,
            DisplayNameOverride: settings?.DisplayNameOverride,
            LogoUrl: settings?.LogoUrl,
            BackgroundImageUrl: settings?.BackgroundImageUrl,
            BackgroundColor: settings?.BackgroundColor,
            PrimaryColor: settings?.PrimaryColor,
            AccentColor: settings?.AccentColor,
            SurfaceColor: settings?.SurfaceColor);

    private static TenantAnnouncementResponse ToAnnouncementResponse(
        Guid businessUnitId,
        TenantAnnouncement? announcement) =>
        new(
            BusinessUnitId: businessUnitId,
            Title: announcement?.Title ?? string.Empty,
            Message: announcement?.Message ?? string.Empty,
            Tone: announcement?.Tone ?? "info",
            IsEnabled: announcement?.IsEnabled ?? false,
            StartsAt: announcement?.StartsAt,
            EndsAt: announcement?.EndsAt,
            IsDismissible: announcement?.IsDismissible ?? true);

    private static bool IsAnnouncementActive(TenantAnnouncement? announcement, DateTimeOffset now) =>
        announcement is { IsEnabled: true }
        && (announcement.StartsAt is null || announcement.StartsAt <= now)
        && (announcement.EndsAt is null || announcement.EndsAt >= now);

    private static Dictionary<string, string[]> ValidateBranding(TenantBrandingSettingsRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        ValidateOptionalImageUrl(errors, nameof(request.LogoUrl), request.LogoUrl);
        ValidateOptionalImageUrl(errors, nameof(request.BackgroundImageUrl), request.BackgroundImageUrl);
        ValidateOptionalHex(errors, nameof(request.BackgroundColor), request.BackgroundColor);
        ValidateOptionalHex(errors, nameof(request.PrimaryColor), request.PrimaryColor);
        ValidateOptionalHex(errors, nameof(request.AccentColor), request.AccentColor);
        ValidateOptionalHex(errors, nameof(request.SurfaceColor), request.SurfaceColor);

        if (request.DisplayNameOverride?.Trim().Length > 200)
        {
            errors["displayNameOverride"] = ["Display name override must be 200 characters or fewer."];
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidateAnnouncement(TenantAnnouncementRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            errors["title"] = ["Title is required."];
        }
        else if (request.Title.Trim().Length > 200)
        {
            errors["title"] = ["Title must be 200 characters or fewer."];
        }

        if (string.IsNullOrWhiteSpace(request.Message))
        {
            errors["message"] = ["Message is required."];
        }
        else if (request.Message.Trim().Length > 1000)
        {
            errors["message"] = ["Message must be 1000 characters or fewer."];
        }

        var tone = request.Tone?.Trim().ToLowerInvariant();
        if (tone is not ("info" or "success" or "warning" or "critical"))
        {
            errors["tone"] = ["Tone must be info, success, warning, or critical."];
        }

        if (request.StartsAt is not null && request.EndsAt is not null && request.StartsAt > request.EndsAt)
        {
            errors["endsAt"] = ["End date must be after the start date."];
        }

        return errors;
    }

    private static void ValidateOptionalHex(IDictionary<string, string[]> errors, string field, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) && !HexColorRegex().IsMatch(value.Trim()))
        {
            errors[ToCamelCase(field)] = ["Color must be a hex color such as #174ea6."];
        }
    }

    private static void ValidateOptionalImageUrl(IDictionary<string, string[]> errors, string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var trimmed = value.Trim();
        if (ImageDataUrlRegex().IsMatch(trimmed))
        {
            if (trimmed.Length > MaximumImageDataUrlLength)
            {
                errors[ToCamelCase(field)] = ["Uploaded image data URL is too large."];
            }

            return;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("https" or "http"))
        {
            errors[ToCamelCase(field)] = ["URL must be an absolute http/https URL or a supported image upload."];
        }
    }

    private static string? NormalizeHexColor(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string ToCamelCase(string value) =>
        string.Concat(value[..1].ToLowerInvariant(), value.AsSpan(1));

    [GeneratedRegex("^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{6})$")]
    private static partial Regex HexColorRegex();

    [GeneratedRegex("^data:image/(?:png|jpeg|jpg|webp|gif|svg\\+xml);base64,[A-Za-z0-9+/=]+$", RegexOptions.IgnoreCase)]
    private static partial Regex ImageDataUrlRegex();
}
