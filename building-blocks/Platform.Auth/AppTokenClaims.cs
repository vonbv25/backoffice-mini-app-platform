namespace Platform.Auth;

public sealed record AppTokenClaims(
    string Subject,
    string Audience,
    string Issuer,
    DateTimeOffset ExpiresAt,
    DateTimeOffset IssuedAt,
    string JwtId,
    Guid AppId,
    string AppKey,
    Guid BusinessUnitId,
    IReadOnlyCollection<Guid> TeamIds,
    IReadOnlyCollection<string> Permissions);
