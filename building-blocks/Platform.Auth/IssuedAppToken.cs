namespace Platform.Auth;

public sealed record IssuedAppToken(string Token, AppTokenClaims Claims);
