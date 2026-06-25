using Platform.Api.Apps;

namespace Platform.Api.AppInstallations;

public sealed record UpdateAppVisibilityScopesRequest(
    IReadOnlyCollection<AppVisibilityScopeRequest> Scopes);

public sealed record AppVisibilityScopeRequest(
    string ScopeType,
    Guid? ScopeId,
    string? ScopeName);

public sealed record AppVisibilityScopesResponse(
    Guid AppInstallationId,
    Guid AppId,
    Guid BusinessUnitId,
    IReadOnlyCollection<AppVisibilityScopeResponse> VisibilityScopes);
