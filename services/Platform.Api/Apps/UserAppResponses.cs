namespace Platform.Api.Apps;

public sealed record UserAppResponse(
    Guid Id,
    string AppKey,
    string Name,
    string Description,
    string? IconUrl,
    string LaunchRoute,
    string Category,
    string InstallationStatus,
    string Version,
    string RemoteEntryUrl,
    string ModuleScope,
    string ExposedModule,
    IReadOnlyCollection<Guid> BusinessUnitIds,
    bool IsAdded);
