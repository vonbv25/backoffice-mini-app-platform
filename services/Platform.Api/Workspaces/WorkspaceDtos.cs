using System.Text.Json;

namespace Platform.Api.Workspaces;

public sealed record CreateWorkspaceRequest(
    string? Name,
    Guid? BusinessUnitId);

public sealed record UpdateWorkspaceRequest(string? Name);

public sealed record ShareWorkspaceRequest(
    string? TargetType,
    Guid TargetId,
    string? AccessLevel);

public sealed record AddWorkspaceWidgetRequest(
    Guid WidgetId,
    int X,
    int Y,
    int Width,
    int Height,
    JsonElement? Config);

public sealed record UpdateWorkspaceWidgetRequest(
    int? X,
    int? Y,
    int? Width,
    int? Height,
    JsonElement? Config);

public sealed record WorkspaceResponse(
    Guid Id,
    string Name,
    Guid OwnerUserId,
    Guid BusinessUnitId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    bool IsOwner,
    bool IsHome,
    string CurrentUserAccessLevel,
    IReadOnlyCollection<WorkspaceWidgetResponse> Widgets,
    IReadOnlyCollection<WorkspaceShareResponse> Shares);

public sealed record WorkspaceWidgetResponse(
    Guid Id,
    Guid WidgetId,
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
    IReadOnlyCollection<string> AllowedOrigins,
    IReadOnlyCollection<string> RequiredAppKeys,
    IReadOnlyCollection<string> Permissions,
    string RequiredPermission,
    string ConfigSchema,
    int X,
    int Y,
    int Width,
    int Height,
    JsonElement Config);

public sealed record WorkspaceShareResponse(
    Guid Id,
    string TargetType,
    Guid TargetId,
    string AccessLevel,
    string TargetName);
