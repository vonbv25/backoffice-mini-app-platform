using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace Platform.Auth;

public sealed class JwtAppTokenValidator : IAppTokenValidator
{
    private readonly AppTokenValidationOptions _options;
    private readonly JwtSecurityTokenHandler _tokenHandler = new() { MapInboundClaims = false };

    public JwtAppTokenValidator(AppTokenValidationOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));

        if (string.IsNullOrWhiteSpace(_options.Issuer))
        {
            throw new ArgumentException("App token issuer must be configured.", nameof(options));
        }

        if (_options.SigningKeys.Count == 0)
        {
            throw new ArgumentException("At least one app token signing key is required.", nameof(options));
        }
    }

    public AppTokenValidationResult ValidateToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return AppTokenValidationResult.Failed("Token is required.");
        }

        try
        {
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _options.Issuer,
                ValidateAudience = _options.Audiences.Count > 0,
                ValidAudiences = _options.Audiences,
                ValidateIssuerSigningKey = true,
                IssuerSigningKeys = _options.SigningKeys.Select(RsaSecurityKeyFactory.CreatePublicKey),
                RequireSignedTokens = true,
                RequireExpirationTime = true,
                ValidateLifetime = true,
                ClockSkew = _options.ClockSkew
            };

            var principal = _tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);

            if (validatedToken is not JwtSecurityToken jwt)
            {
                return AppTokenValidationResult.Failed("Token format is not supported.");
            }

            if (!string.Equals(jwt.Header.Alg, SecurityAlgorithms.RsaSha256, StringComparison.Ordinal))
            {
                return AppTokenValidationResult.Failed("Token signing algorithm is not supported.");
            }

            return AppTokenValidationResult.Success(ReadClaims(principal, jwt));
        }
        catch (SecurityTokenException exception)
        {
            return AppTokenValidationResult.Failed(exception.Message);
        }
        catch (ArgumentException exception)
        {
            return AppTokenValidationResult.Failed(exception.Message);
        }
        catch (JsonException exception)
        {
            return AppTokenValidationResult.Failed(exception.Message);
        }
        catch (FormatException exception)
        {
            return AppTokenValidationResult.Failed(exception.Message);
        }
    }

    private static AppTokenClaims ReadClaims(ClaimsPrincipal principal, JwtSecurityToken jwt)
    {
        var subject = RequiredClaim(principal, JwtRegisteredClaimNames.Sub);
        var jwtId = RequiredClaim(principal, JwtRegisteredClaimNames.Jti);
        var appId = Guid.Parse(RequiredClaim(principal, AppTokenClaimNames.AppId));
        var appKey = RequiredClaim(principal, AppTokenClaimNames.AppKey);
        var businessUnitId = Guid.Parse(RequiredClaim(principal, AppTokenClaimNames.BusinessUnitId));
        var teamIds = ReadJsonArray<Guid>(principal, AppTokenClaimNames.TeamIds);
        var permissions = ReadJsonArray<string>(principal, AppTokenClaimNames.Permissions);
        var issuedAt = DateTimeOffset.FromUnixTimeSeconds(
            long.Parse(RequiredClaim(principal, JwtRegisteredClaimNames.Iat), CultureInfo.InvariantCulture));

        return new AppTokenClaims(
            Subject: subject,
            Audience: jwt.Audiences.Single(),
            Issuer: jwt.Issuer,
            ExpiresAt: new DateTimeOffset(jwt.ValidTo, TimeSpan.Zero),
            IssuedAt: issuedAt,
            JwtId: jwtId,
            AppId: appId,
            AppKey: appKey,
            BusinessUnitId: businessUnitId,
            TeamIds: teamIds,
            Permissions: permissions);
    }

    private static string RequiredClaim(ClaimsPrincipal principal, string claimType) =>
        principal.FindFirst(claimType)?.Value
        ?? throw new FormatException($"Required claim '{claimType}' is missing.");

    private static T[] ReadJsonArray<T>(ClaimsPrincipal principal, string claimType) =>
        JsonSerializer.Deserialize<T[]>(RequiredClaim(principal, claimType))
        ?? throw new FormatException($"Required claim '{claimType}' is invalid.");
}
