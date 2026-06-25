namespace Platform.Api.AppInstallations;

public sealed record AppVisibilityScopeUpdateResult(
    AppVisibilityScopeUpdateResultStatus Status,
    AppVisibilityScopesResponse? Response = null,
    IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public static AppVisibilityScopeUpdateResult Updated(AppVisibilityScopesResponse response) =>
        new(AppVisibilityScopeUpdateResultStatus.Updated, Response: response);

    public static AppVisibilityScopeUpdateResult InstallationNotFound() =>
        new(AppVisibilityScopeUpdateResultStatus.InstallationNotFound);

    public static AppVisibilityScopeUpdateResult Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(AppVisibilityScopeUpdateResultStatus.Invalid, Errors: errors);
}

public enum AppVisibilityScopeUpdateResultStatus
{
    Updated,
    InstallationNotFound,
    Invalid
}
