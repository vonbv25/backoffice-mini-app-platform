namespace Platform.Api.AppTokens;

public sealed record AppTokenIssueResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    int ExpiresInSeconds,
    Guid AppId,
    string AppKey,
    Guid BusinessUnitId,
    IReadOnlyCollection<Guid> TeamIds,
    IReadOnlyCollection<string> Permissions);
