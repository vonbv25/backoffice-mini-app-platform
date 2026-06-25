using Platform.Api.Entities;

namespace Platform.Api.AppManifests;

public interface IAppManifestLoader
{
    Task<AppManifestLoadResult> LoadAsync(
        AppCatalogItem app,
        CancellationToken cancellationToken);
}

public sealed record AppManifestLoadResult(
    AppManifestDto? Manifest,
    string? Error)
{
    public bool IsSuccess => Manifest is not null && string.IsNullOrWhiteSpace(Error);

    public static AppManifestLoadResult Success(AppManifestDto manifest) => new(manifest, null);

    public static AppManifestLoadResult Failure(string error) => new(null, error);
}
