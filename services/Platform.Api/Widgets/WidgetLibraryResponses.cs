namespace Platform.Api.Widgets;

public sealed record WidgetLibraryItemResponse(
    Guid Id,
    string WidgetKey,
    string Name,
    string Description,
    Guid AppId,
    string AppKey,
    string AppName,
    string AppVersion,
    string RemoteEntryUrl,
    string ModuleScope,
    string ExposedModule,
    int DefaultWidth,
    int DefaultHeight,
    string RequiredPermission,
    string ConfigSchema,
    IReadOnlyCollection<string> RequiredAppKeys,
    IReadOnlyCollection<string> AllowedOrigins,
    IReadOnlyCollection<string> Permissions);
