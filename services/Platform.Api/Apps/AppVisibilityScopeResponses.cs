namespace Platform.Api.Apps;

public sealed record AppVisibilityScopeResponse(
    string ScopeType,
    Guid ScopeId,
    string DisplayName);
