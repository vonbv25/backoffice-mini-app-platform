namespace Platform.Auth;

public sealed class AppTokenIssuerOptions
{
    public string Issuer { get; init; } = "";

    public string AudiencePrefix { get; init; } = "app:";

    public TimeSpan Expiry { get; init; } = TimeSpan.FromMinutes(15);

    public AppTokenKeyOptions SigningKey { get; init; } = new();
}
