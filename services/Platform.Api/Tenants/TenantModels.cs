using System.Text.Json.Serialization;

namespace Platform.Api.Tenants;

public sealed record TenantSummaryResponse(
    Guid Id,
    string Code,
    string Name,
    bool CanManage);

public sealed record TenantAppAvailabilityResponse(
    Guid AppId,
    string AppKey,
    string Name,
    string Description,
    string Category,
    string Version,
    bool IsCatalogEnabled,
    Guid? InstallationId,
    string Status,
    bool IsInstalled,
    bool IsEnabledForTenant);

public sealed record TenantWidgetAvailabilityResponse(
    Guid WidgetId,
    string WidgetKey,
    string Name,
    string Description,
    Guid AppId,
    string AppKey,
    string AppName,
    bool IsEnabledForTenant);

public sealed record UpdateTenantAvailabilityRequest(bool IsEnabled);

public sealed record TenantBrandingSettingsRequest(
    string? DisplayNameOverride,
    string? LogoUrl,
    string? BackgroundImageUrl,
    string? BackgroundColor,
    string? PrimaryColor,
    string? AccentColor,
    string? SurfaceColor);

public sealed record TenantBrandingSettingsResponse(
    Guid BusinessUnitId,
    string BusinessUnitName,
    string? DisplayNameOverride,
    string? LogoUrl,
    string? BackgroundImageUrl,
    string? BackgroundColor,
    string? PrimaryColor,
    string? AccentColor,
    string? SurfaceColor);

public sealed record TenantAnnouncementRequest(
    string? Title,
    string? Message,
    string? Tone,
    bool IsEnabled,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    bool IsDismissible);

public sealed record TenantAnnouncementResponse(
    Guid BusinessUnitId,
    string Title,
    string Message,
    string Tone,
    bool IsEnabled,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    bool IsDismissible);

public sealed record TenantShellSettingsResponse(
    TenantBrandingSettingsResponse? Branding,
    TenantAnnouncementResponse? Announcement);

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TenantOperationStatus
{
    Success,
    Forbidden,
    BusinessUnitNotFound,
    AppNotFound,
    AppNotInstalled,
    WidgetNotFound,
    Invalid
}

public sealed record TenantOperationResult<T>(
    TenantOperationStatus Status,
    T? Value = default,
    IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public static TenantOperationResult<T> Success(T value) =>
        new(TenantOperationStatus.Success, value);

    public static TenantOperationResult<T> Forbidden() =>
        new(TenantOperationStatus.Forbidden);

    public static TenantOperationResult<T> BusinessUnitNotFound() =>
        new(TenantOperationStatus.BusinessUnitNotFound);

    public static TenantOperationResult<T> AppNotFound() =>
        new(TenantOperationStatus.AppNotFound);

    public static TenantOperationResult<T> AppNotInstalled() =>
        new(TenantOperationStatus.AppNotInstalled);

    public static TenantOperationResult<T> WidgetNotFound() =>
        new(TenantOperationStatus.WidgetNotFound);

    public static TenantOperationResult<T> Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(TenantOperationStatus.Invalid, Errors: errors);
}
