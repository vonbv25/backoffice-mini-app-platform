namespace DocumentTracking.Api.Authentication;

public sealed class DocumentTrackingAppTokenOptions
{
    public const string SectionName = "AppTokens";

    public string Issuer { get; init; } = "https://platform.local";

    public string Audience { get; init; } = "app:document-tracking";

    public string JwksUrl { get; init; } = "http://localhost:54317/.well-known/jwks.json";

    public TimeSpan ClockSkew { get; init; } = TimeSpan.FromMinutes(1);
}
