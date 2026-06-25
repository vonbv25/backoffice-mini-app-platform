namespace Platform.Api.AppManifests;

public sealed record AppManifestValidationResult(
    IReadOnlyCollection<AppManifestValidationError> Errors)
{
    public bool IsValid => Errors.Count == 0;

    public static AppManifestValidationResult Valid { get; } = new([]);
}
