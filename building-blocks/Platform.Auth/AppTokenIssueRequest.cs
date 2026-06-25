namespace Platform.Auth;

public sealed record AppTokenIssueRequest(
    Guid SubjectUserId,
    Guid AppId,
    string AppKey,
    Guid BusinessUnitId,
    IReadOnlyCollection<Guid> TeamIds,
    IReadOnlyCollection<string> Permissions,
    string? Audience = null,
    DateTimeOffset? IssuedAt = null,
    TimeSpan? ExpiresIn = null,
    string? JwtId = null);
