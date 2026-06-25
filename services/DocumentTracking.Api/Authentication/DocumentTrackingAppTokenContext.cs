namespace DocumentTracking.Api.Authentication;

public sealed record DocumentTrackingAppTokenContext(
    Guid UserId,
    Guid AppId,
    string AppKey,
    Guid BusinessUnitId,
    IReadOnlyCollection<Guid> TeamIds,
    IReadOnlyCollection<string> Permissions)
{
    public bool HasPermission(string permission) =>
        Permissions.Contains(permission, StringComparer.Ordinal);
}
