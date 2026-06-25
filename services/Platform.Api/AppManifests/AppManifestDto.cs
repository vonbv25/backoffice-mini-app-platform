namespace Platform.Api.AppManifests;

public sealed record AppManifestDto(
    string? AppKey,
    string? Name,
    string? Version,
    string? Description,
    string? RemoteEntryUrl,
    string? ModuleScope,
    string? ExposedModule,
    IReadOnlyCollection<string>? AllowedOrigins,
    IReadOnlyCollection<string>? Permissions,
    IReadOnlyCollection<AppManifestWidgetDto>? Widgets);

public sealed record AppManifestWidgetDto(
    string? WidgetKey,
    string? Name,
    string? Description,
    string? RemoteEntryUrl,
    string? ModuleScope,
    string? ExposedModule,
    int? DefaultWidth,
    int? DefaultHeight,
    string? RequiredPermission,
    string? ConfigSchema,
    IReadOnlyCollection<string>? RequiredAppKeys = null);
