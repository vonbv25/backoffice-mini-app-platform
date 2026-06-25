namespace Platform.Auth;

public sealed class AppTokenValidationOptions
{
    public string Issuer { get; init; } = "";

    public IReadOnlyCollection<string> Audiences { get; init; } = [];

    public IReadOnlyCollection<AppTokenKeyOptions> SigningKeys { get; init; } = [];

    public TimeSpan ClockSkew { get; init; } = TimeSpan.FromMinutes(1);
}
