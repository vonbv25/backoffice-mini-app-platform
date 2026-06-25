namespace Platform.Api.AppManifests;

public sealed record AppManifestValidationError(
    string Field,
    string Message);
