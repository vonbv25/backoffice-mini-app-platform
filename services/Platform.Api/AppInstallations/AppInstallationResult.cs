using Platform.Api.AppManifests;

namespace Platform.Api.AppInstallations;

public sealed record AppInstallationResult(
    AppInstallationResultStatus Status,
    AppInstallationResponse? Installation = null,
    string? Error = null,
    IReadOnlyCollection<AppManifestValidationError>? ValidationErrors = null)
{
    public static AppInstallationResult Installed(AppInstallationResponse installation) =>
        new(AppInstallationResultStatus.Installed, installation);

    public static AppInstallationResult AlreadyInstalled(AppInstallationResponse installation) =>
        new(AppInstallationResultStatus.AlreadyInstalled, installation);

    public static AppInstallationResult AppNotFound() =>
        new(AppInstallationResultStatus.AppNotFound);

    public static AppInstallationResult BusinessUnitNotFound() =>
        new(AppInstallationResultStatus.BusinessUnitNotFound);

    public static AppInstallationResult ManifestLoadFailed(string error) =>
        new(AppInstallationResultStatus.ManifestLoadFailed, Error: error);

    public static AppInstallationResult ManifestInvalid(IReadOnlyCollection<AppManifestValidationError> errors) =>
        new(AppInstallationResultStatus.ManifestInvalid, ValidationErrors: errors);
}

public enum AppInstallationResultStatus
{
    Installed,
    AlreadyInstalled,
    AppNotFound,
    BusinessUnitNotFound,
    ManifestLoadFailed,
    ManifestInvalid
}
