namespace Platform.Auth;

public sealed record AppTokenValidationResult(bool IsValid, AppTokenClaims? Claims, string? Error)
{
    public static AppTokenValidationResult Success(AppTokenClaims claims) =>
        new(true, claims, null);

    public static AppTokenValidationResult Failed(string error) =>
        new(false, null, error);
}
