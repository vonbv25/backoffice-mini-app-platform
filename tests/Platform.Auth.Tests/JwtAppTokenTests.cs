using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using Platform.Auth;

namespace Platform.Auth.Tests;

public sealed class JwtAppTokenTests
{
    [Fact]
    public void IssueToken_creates_signed_jwt_with_required_app_claims()
    {
        var keyOptions = CreateKeyOptions();
        var issuer = CreateIssuer(keyOptions);
        var request = CreateRequest();

        var issuedToken = issuer.IssueToken(request);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(issuedToken.Token);

        Assert.Equal("https://platform.local", jwt.Issuer);
        Assert.Equal("app:procurement", jwt.Audiences.Single());
        Assert.Equal(request.SubjectUserId.ToString(), jwt.Claims.Single(claim => claim.Type == JwtRegisteredClaimNames.Sub).Value);
        Assert.Equal(request.AppId.ToString(), jwt.Claims.Single(claim => claim.Type == AppTokenClaimNames.AppId).Value);
        Assert.Equal("procurement", jwt.Claims.Single(claim => claim.Type == AppTokenClaimNames.AppKey).Value);
        Assert.Equal(request.BusinessUnitId.ToString(), jwt.Claims.Single(claim => claim.Type == AppTokenClaimNames.BusinessUnitId).Value);
        Assert.Contains("procurement.view", jwt.Claims.Single(claim => claim.Type == AppTokenClaimNames.Permissions).Value);
        Assert.Contains(request.TeamIds.First().ToString(), jwt.Claims.Single(claim => claim.Type == AppTokenClaimNames.TeamIds).Value);
        Assert.Equal(keyOptions.KeyId, jwt.Header.Kid);
        Assert.Equal("RS256", jwt.Header.Alg);
    }

    [Fact]
    public void ValidateToken_accepts_token_signed_with_matching_public_key()
    {
        var keyOptions = CreateKeyOptions();
        var issuer = CreateIssuer(keyOptions);
        var validator = CreateValidator(keyOptions);
        var request = CreateRequest();

        var issuedToken = issuer.IssueToken(request);
        var result = validator.ValidateToken(issuedToken.Token);

        Assert.True(result.IsValid, result.Error);
        Assert.NotNull(result.Claims);
        Assert.Equal(request.SubjectUserId.ToString(), result.Claims.Subject);
        Assert.Equal("app:procurement", result.Claims.Audience);
        Assert.Equal(request.AppId, result.Claims.AppId);
        Assert.Equal("procurement", result.Claims.AppKey);
        Assert.Equal(request.BusinessUnitId, result.Claims.BusinessUnitId);
        Assert.Equal(request.TeamIds, result.Claims.TeamIds);
        Assert.Equal(["procurement.approve_request", "procurement.create_request", "procurement.view"], result.Claims.Permissions);
    }

    [Fact]
    public void ValidateToken_rejects_wrong_audience()
    {
        var keyOptions = CreateKeyOptions();
        var issuer = CreateIssuer(keyOptions);
        var validator = CreateValidator(keyOptions, audiences: ["app:inventory"]);

        var issuedToken = issuer.IssueToken(CreateRequest());
        var result = validator.ValidateToken(issuedToken.Token);

        Assert.False(result.IsValid);
        Assert.Null(result.Claims);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void ValidateToken_rejects_expired_token()
    {
        var keyOptions = CreateKeyOptions();
        var issuer = CreateIssuer(keyOptions);
        var validator = CreateValidator(keyOptions, clockSkew: TimeSpan.Zero);
        var request = CreateRequest(
            issuedAt: DateTimeOffset.UtcNow.AddMinutes(-30),
            expiresIn: TimeSpan.FromMinutes(1));

        var issuedToken = issuer.IssueToken(request);
        var result = validator.ValidateToken(issuedToken.Token);

        Assert.False(result.IsValid);
        Assert.Null(result.Claims);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void CreatePublicJwks_exports_rsa_public_key_metadata()
    {
        var keyOptions = CreateKeyOptions();

        var jwks = RsaSecurityKeyFactory.CreatePublicJwks(keyOptions);
        var key = Assert.Single(jwks.Keys);

        Assert.Equal("RSA", key.KeyType);
        Assert.Equal("sig", key.PublicKeyUse);
        Assert.Equal(keyOptions.KeyId, key.KeyId);
        Assert.Equal("RS256", key.Algorithm);
        Assert.False(string.IsNullOrWhiteSpace(key.Modulus));
        Assert.False(string.IsNullOrWhiteSpace(key.Exponent));
    }

    private static JwtAppTokenIssuer CreateIssuer(AppTokenKeyOptions keyOptions) =>
        new(new AppTokenIssuerOptions
        {
            Issuer = "https://platform.local",
            AudiencePrefix = "app:",
            Expiry = TimeSpan.FromMinutes(15),
            SigningKey = keyOptions
        });

    private static JwtAppTokenValidator CreateValidator(
        AppTokenKeyOptions keyOptions,
        IReadOnlyCollection<string>? audiences = null,
        TimeSpan? clockSkew = null) =>
        new(new AppTokenValidationOptions
        {
            Issuer = "https://platform.local",
            Audiences = audiences ?? ["app:procurement"],
            SigningKeys = [keyOptions],
            ClockSkew = clockSkew ?? TimeSpan.FromMinutes(1)
        });

    private static AppTokenIssueRequest CreateRequest(
        DateTimeOffset? issuedAt = null,
        TimeSpan? expiresIn = null) =>
        new(
            SubjectUserId: Guid.Parse("10000000-0000-0000-0000-000000000001"),
            AppId: Guid.Parse("07000000-0000-0000-0000-000000000001"),
            AppKey: "procurement",
            BusinessUnitId: Guid.Parse("20000000-0000-0000-0000-000000000001"),
            TeamIds:
            [
                Guid.Parse("30000000-0000-0000-0000-000000000001"),
                Guid.Parse("30000000-0000-0000-0000-000000000002")
            ],
            Permissions:
            [
                "procurement.view",
                "procurement.create_request",
                "procurement.approve_request"
            ],
            IssuedAt: issuedAt,
            ExpiresIn: expiresIn);

    private static AppTokenKeyOptions CreateKeyOptions()
    {
        using var rsa = RSA.Create(2048);

        return new AppTokenKeyOptions
        {
            KeyId = "test-key-1",
            PrivateKeyPem = rsa.ExportRSAPrivateKeyPem(),
            PublicKeyPem = rsa.ExportSubjectPublicKeyInfoPem()
        };
    }
}
