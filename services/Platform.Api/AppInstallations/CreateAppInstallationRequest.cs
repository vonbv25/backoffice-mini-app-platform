namespace Platform.Api.AppInstallations;

public sealed record CreateAppInstallationRequest(
    Guid AppId,
    Guid BusinessUnitId);
