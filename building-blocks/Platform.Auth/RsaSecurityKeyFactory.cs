using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace Platform.Auth;

public static class RsaSecurityKeyFactory
{
    public static RsaSecurityKey CreatePrivateKey(AppTokenKeyOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.PrivateKeyPem))
        {
            throw new ArgumentException("Private signing key PEM is required.", nameof(options));
        }

        var rsa = RSA.Create();
        rsa.ImportFromPem(NormalizePem(options.PrivateKeyPem));

        return CreateSecurityKey(rsa, options);
    }

    public static RsaSecurityKey CreatePublicKey(AppTokenKeyOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var pem = string.IsNullOrWhiteSpace(options.PublicKeyPem)
            ? options.PrivateKeyPem
            : options.PublicKeyPem;

        if (string.IsNullOrWhiteSpace(pem))
        {
            throw new ArgumentException("Public signing key PEM is required.", nameof(options));
        }

        var rsa = RSA.Create();
        rsa.ImportFromPem(NormalizePem(pem));

        return CreateSecurityKey(rsa, options);
    }

    public static JsonWebKeySetDto CreatePublicJwks(AppTokenKeyOptions options)
    {
        var securityKey = CreatePublicKey(options);
        var parameters = securityKey.Rsa.ExportParameters(false);
        var modulus = parameters.Modulus
            ?? throw new ArgumentException("RSA public key modulus is missing.", nameof(options));
        var exponent = parameters.Exponent
            ?? throw new ArgumentException("RSA public key exponent is missing.", nameof(options));

        return new JsonWebKeySetDto(
        [
            new JsonWebKeyDto(
                KeyType: "RSA",
                PublicKeyUse: "sig",
                KeyId: securityKey.KeyId,
                Algorithm: SecurityAlgorithms.RsaSha256,
                Modulus: Base64UrlEncoder.Encode(modulus),
                Exponent: Base64UrlEncoder.Encode(exponent))
        ]);
    }

    private static RsaSecurityKey CreateSecurityKey(RSA rsa, AppTokenKeyOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.KeyId))
        {
            throw new ArgumentException("Signing key ID is required.", nameof(options));
        }

        return new RsaSecurityKey(rsa)
        {
            KeyId = options.KeyId
        };
    }

    private static string NormalizePem(string pem) =>
        pem.Replace("\\n", "\n", StringComparison.Ordinal);
}
