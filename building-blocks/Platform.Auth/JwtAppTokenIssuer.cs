using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace Platform.Auth;

public sealed class JwtAppTokenIssuer : IAppTokenIssuer
{
    private readonly AppTokenIssuerOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly JwtSecurityTokenHandler _tokenHandler = new() { MapInboundClaims = false };

    public JwtAppTokenIssuer(AppTokenIssuerOptions options, TimeProvider? timeProvider = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _timeProvider = timeProvider ?? TimeProvider.System;

        if (string.IsNullOrWhiteSpace(_options.Issuer))
        {
            throw new ArgumentException("App token issuer must be configured.", nameof(options));
        }

        if (_options.Expiry <= TimeSpan.Zero)
        {
            throw new ArgumentException("App token expiry must be greater than zero.", nameof(options));
        }
    }

    public IssuedAppToken IssueToken(AppTokenIssueRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.SubjectUserId == Guid.Empty)
        {
            throw new ArgumentException("Subject user ID is required.", nameof(request));
        }

        if (request.AppId == Guid.Empty)
        {
            throw new ArgumentException("App ID is required.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.AppKey))
        {
            throw new ArgumentException("App key is required.", nameof(request));
        }

        if (request.BusinessUnitId == Guid.Empty)
        {
            throw new ArgumentException("Business unit ID is required.", nameof(request));
        }

        var issuedAt = request.IssuedAt ?? _timeProvider.GetUtcNow();
        var expiresIn = request.ExpiresIn ?? _options.Expiry;
        var expiresAt = issuedAt.Add(expiresIn);

        if (expiresAt <= issuedAt)
        {
            throw new ArgumentException("App token expiry must be after issued-at time.", nameof(request));
        }

        var audience = string.IsNullOrWhiteSpace(request.Audience)
            ? $"{_options.AudiencePrefix}{request.AppKey}"
            : request.Audience;
        var jwtId = string.IsNullOrWhiteSpace(request.JwtId)
            ? Guid.NewGuid().ToString("N")
            : request.JwtId;
        var teamIds = request.TeamIds.Distinct().ToArray();
        var permissions = request.Permissions
            .Where(permission => !string.IsNullOrWhiteSpace(permission))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        var appTokenClaims = new AppTokenClaims(
            Subject: request.SubjectUserId.ToString(),
            Audience: audience,
            Issuer: _options.Issuer,
            ExpiresAt: expiresAt,
            IssuedAt: issuedAt,
            JwtId: jwtId,
            AppId: request.AppId,
            AppKey: request.AppKey,
            BusinessUnitId: request.BusinessUnitId,
            TeamIds: teamIds,
            Permissions: permissions);

        var securityKey = RsaSecurityKeyFactory.CreatePrivateKey(_options.SigningKey);
        var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.RsaSha256);
        var jwt = new JwtSecurityToken(
            issuer: appTokenClaims.Issuer,
            audience: appTokenClaims.Audience,
            claims: ToJwtClaims(appTokenClaims),
            notBefore: appTokenClaims.IssuedAt.UtcDateTime,
            expires: appTokenClaims.ExpiresAt.UtcDateTime,
            signingCredentials: signingCredentials);

        return new IssuedAppToken(_tokenHandler.WriteToken(jwt), appTokenClaims);
    }

    private static Claim[] ToJwtClaims(AppTokenClaims claims) =>
    [
        new(JwtRegisteredClaimNames.Sub, claims.Subject),
        new(JwtRegisteredClaimNames.Jti, claims.JwtId),
        new(
            JwtRegisteredClaimNames.Iat,
            EpochTime.GetIntDate(claims.IssuedAt.UtcDateTime).ToString(CultureInfo.InvariantCulture),
            ClaimValueTypes.Integer64),
        new(AppTokenClaimNames.AppId, claims.AppId.ToString()),
        new(AppTokenClaimNames.AppKey, claims.AppKey),
        new(AppTokenClaimNames.BusinessUnitId, claims.BusinessUnitId.ToString()),
        new(AppTokenClaimNames.TeamIds, JsonSerializer.Serialize(claims.TeamIds)),
        new(AppTokenClaimNames.Permissions, JsonSerializer.Serialize(claims.Permissions))
    ];
}
