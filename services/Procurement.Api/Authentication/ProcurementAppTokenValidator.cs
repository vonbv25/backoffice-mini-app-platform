using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Platform.Auth;

namespace Procurement.Api.Authentication;

public sealed class ProcurementAppTokenValidator(
    HttpClient httpClient,
    IOptions<ProcurementAppTokenOptions> options)
{
    private readonly JwtSecurityTokenHandler _tokenHandler = new() { MapInboundClaims = false };

    public async Task<ProcurementAppTokenValidationResult> ValidateAsync(
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var authorizationHeader = request.Headers.Authorization.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authorizationHeader))
        {
            return ProcurementAppTokenValidationResult.MissingToken("Bearer token is required.");
        }

        const string bearerPrefix = "Bearer ";
        if (!authorizationHeader.StartsWith(bearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return ProcurementAppTokenValidationResult.MissingToken("Authorization header must use the Bearer scheme.");
        }

        var token = authorizationHeader[bearerPrefix.Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            return ProcurementAppTokenValidationResult.MissingToken("Bearer token is required.");
        }

        return await ValidateTokenAsync(token, cancellationToken);
    }

    public async Task<ProcurementAppTokenValidationResult> ValidateTokenAsync(
        string token,
        CancellationToken cancellationToken)
    {
        try
        {
            var jwks = await LoadJwksAsync(cancellationToken);
            var validationOptions = options.Value;
            var principal = _tokenHandler.ValidateToken(
                token,
                new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = validationOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = validationOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKeys = jwks.Keys,
                    RequireSignedTokens = true,
                    RequireExpirationTime = true,
                    ValidateLifetime = true,
                    ClockSkew = validationOptions.ClockSkew
                },
                out var validatedToken);

            if (validatedToken is not JwtSecurityToken jwt)
            {
                return ProcurementAppTokenValidationResult.InvalidToken("Token format is not supported.");
            }

            if (!string.Equals(jwt.Header.Alg, SecurityAlgorithms.RsaSha256, StringComparison.Ordinal))
            {
                return ProcurementAppTokenValidationResult.InvalidToken("Token signing algorithm is not supported.");
            }

            return ProcurementAppTokenValidationResult.Success(ReadContext(principal));
        }
        catch (SecurityTokenException exception)
        {
            return ProcurementAppTokenValidationResult.InvalidToken(exception.Message);
        }
        catch (ArgumentException exception)
        {
            return ProcurementAppTokenValidationResult.InvalidToken(exception.Message);
        }
        catch (FormatException exception)
        {
            return ProcurementAppTokenValidationResult.InvalidToken(exception.Message);
        }
        catch (JsonException exception)
        {
            return ProcurementAppTokenValidationResult.InvalidToken(exception.Message);
        }
    }

    private async Task<JsonWebKeySet> LoadJwksAsync(CancellationToken cancellationToken)
    {
        var jwksJson = await httpClient.GetStringAsync(options.Value.JwksUrl, cancellationToken);
        var jwks = new JsonWebKeySet(jwksJson);

        if (jwks.Keys.Count == 0)
        {
            throw new SecurityTokenInvalidSigningKeyException("Platform JWKS did not contain signing keys.");
        }

        return jwks;
    }

    private static ProcurementAppTokenContext ReadContext(ClaimsPrincipal principal)
    {
        var appKey = RequiredClaim(principal, AppTokenClaimNames.AppKey);
        if (!string.Equals(appKey, "procurement", StringComparison.Ordinal))
        {
            throw new FormatException("Token appKey is not valid for Procurement.Api.");
        }

        return new ProcurementAppTokenContext(
            UserId: Guid.Parse(RequiredClaim(principal, JwtRegisteredClaimNames.Sub)),
            AppId: Guid.Parse(RequiredClaim(principal, AppTokenClaimNames.AppId)),
            AppKey: appKey,
            BusinessUnitId: Guid.Parse(RequiredClaim(principal, AppTokenClaimNames.BusinessUnitId)),
            TeamIds: ReadJsonArray<Guid>(principal, AppTokenClaimNames.TeamIds),
            Permissions: ReadJsonArray<string>(principal, AppTokenClaimNames.Permissions));
    }

    private static string RequiredClaim(ClaimsPrincipal principal, string claimType) =>
        principal.FindFirst(claimType)?.Value
        ?? throw new FormatException($"Required claim '{claimType}' is missing.");

    private static T[] ReadJsonArray<T>(ClaimsPrincipal principal, string claimType) =>
        JsonSerializer.Deserialize<T[]>(RequiredClaim(principal, claimType))
        ?? throw new FormatException($"Required claim '{claimType}' is invalid.");
}
