using System.Security.Cryptography;
using Platform.Auth;

namespace Platform.Api.AppTokens;

public sealed class PlatformAppTokenOptions
{
    public const string SectionName = "AppTokens";

    public string Issuer { get; set; } = "https://platform.local";

    public string AudiencePrefix { get; set; } = "app:";

    public TimeSpan Expiry { get; set; } = TimeSpan.FromMinutes(15);

    public AppTokenKeyOptions SigningKey { get; set; } = new()
    {
        KeyId = "platform-dev-ephemeral"
    };

    public AppTokenIssuerOptions ToIssuerOptions() =>
        new()
        {
            Issuer = Issuer,
            AudiencePrefix = AudiencePrefix,
            Expiry = Expiry,
            SigningKey = SigningKey
        };

    public static PlatformAppTokenOptions FromConfiguration(
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var options = configuration
            .GetSection(SectionName)
            .Get<PlatformAppTokenOptions>() ?? new PlatformAppTokenOptions();

        if (!string.IsNullOrWhiteSpace(options.SigningKey.PrivateKeyPem))
        {
            return options;
        }

        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException("AppTokens:SigningKey:PrivateKeyPem must be configured outside development.");
        }

        using var rsa = RSA.Create(2048);
        options.SigningKey = new AppTokenKeyOptions
        {
            KeyId = string.IsNullOrWhiteSpace(options.SigningKey.KeyId)
                ? "platform-dev-ephemeral"
                : options.SigningKey.KeyId,
            PrivateKeyPem = rsa.ExportRSAPrivateKeyPem(),
            PublicKeyPem = rsa.ExportSubjectPublicKeyInfoPem()
        };

        return options;
    }
}
