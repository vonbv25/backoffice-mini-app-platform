using Platform.Api.Apps;

namespace Platform.Api.AppCatalog;

public sealed record AppCatalogItemResponse(
    Guid Id,
    string Slug,
    string Name,
    string Description,
    string Publisher,
    string Category,
    string Version,
    string ManifestUrl,
    string RemoteEntryUrl,
    string ModuleScope,
    string ExposedModule,
    bool IsEnabled,
    BusinessUnitAppInstallationResponse? Installation);

public sealed record BusinessUnitAppInstallationResponse(
    Guid Id,
    Guid BusinessUnitId,
    string Status,
    IReadOnlyCollection<AppVisibilityScopeResponse> VisibilityScopes);
