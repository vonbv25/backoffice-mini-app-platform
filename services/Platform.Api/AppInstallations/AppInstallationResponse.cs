using Platform.Api.Apps;

namespace Platform.Api.AppInstallations;

public sealed record AppInstallationResponse(
    Guid Id,
    Guid AppId,
    Guid BusinessUnitId,
    string AppKey,
    string AppName,
    string AppVersion,
    string Status,
    bool WasCreated,
    DateTimeOffset InstalledAt,
    IReadOnlyCollection<string> Permissions,
    IReadOnlyCollection<AppVisibilityScopeResponse> VisibilityScopes);
