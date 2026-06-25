namespace Procurement.Api.Authentication;

public sealed class ProcurementAppTokenOptions
{
    public const string SectionName = "AppTokens";

    public string Issuer { get; init; } = "https://platform.local";

    public string Audience { get; init; } = "app:procurement";

    public string JwksUrl { get; init; } = "http://localhost:54317/.well-known/jwks.json";

    public TimeSpan ClockSkew { get; init; } = TimeSpan.FromMinutes(1);
}
