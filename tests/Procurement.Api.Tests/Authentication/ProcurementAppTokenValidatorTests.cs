using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Platform.Auth;
using Procurement.Api.Authentication;
using Procurement.Api.Authorization;

namespace Procurement.Api.Tests.Authentication;

public sealed class ProcurementAppTokenValidatorTests
{
    private static readonly Guid UserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000001");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid TeamId = Guid.Parse("03000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Protected_test_endpoint_accepts_valid_procurement_token()
    {
        using var signingKey = TestSigningKey.Create();
        var validator = CreateValidator(signingKey.Options);
        var httpContext = CreateHttpContext(IssueToken(signingKey.Options));

        var result = await AppTokenTestEndpoint.HandleAsync(httpContext, validator, CancellationToken.None);

        AssertStatusCode(result, StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Validator_extracts_user_business_unit_teams_and_permissions()
    {
        using var signingKey = TestSigningKey.Create();
        var validator = CreateValidator(signingKey.Options);

        var result = await validator.ValidateTokenAsync(IssueToken(signingKey.Options), CancellationToken.None);

        Assert.Equal(ProcurementAppTokenValidationStatus.Success, result.Status);
        Assert.NotNull(result.Context);
        Assert.Equal(UserId, result.Context.UserId);
        Assert.Equal(AppId, result.Context.AppId);
        Assert.Equal("procurement", result.Context.AppKey);
        Assert.Equal(BusinessUnitId, result.Context.BusinessUnitId);
        Assert.Equal([TeamId], result.Context.TeamIds);
        Assert.Equal(
            ["procurement.approve_request", "procurement.create_request", "procurement.view"],
            result.Context.Permissions);
    }

    [Fact]
    public async Task Protected_test_endpoint_rejects_missing_token()
    {
        using var signingKey = TestSigningKey.Create();
        var validator = CreateValidator(signingKey.Options);
        var httpContext = CreateHttpContext(token: null);

        var result = await AppTokenTestEndpoint.HandleAsync(httpContext, validator, CancellationToken.None);

        AssertStatusCode(result, StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task Protected_test_endpoint_rejects_expired_token()
    {
        using var signingKey = TestSigningKey.Create();
        var validator = CreateValidator(signingKey.Options, clockSkew: TimeSpan.Zero);
        var token = IssueToken(
            signingKey.Options,
            issuedAt: DateTimeOffset.UtcNow.AddMinutes(-30),
            expiresIn: TimeSpan.FromMinutes(1));
        var httpContext = CreateHttpContext(token);

        var result = await AppTokenTestEndpoint.HandleAsync(httpContext, validator, CancellationToken.None);

        AssertStatusCode(result, StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task Protected_test_endpoint_rejects_invalid_token()
    {
        using var signingKey = TestSigningKey.Create();
        var validator = CreateValidator(signingKey.Options);
        var httpContext = CreateHttpContext("not-a-valid-jwt");

        var result = await AppTokenTestEndpoint.HandleAsync(httpContext, validator, CancellationToken.None);

        AssertStatusCode(result, StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task Protected_test_endpoint_rejects_wrong_audience_token()
    {
        using var signingKey = TestSigningKey.Create();
        var validator = CreateValidator(signingKey.Options);
        var httpContext = CreateHttpContext(IssueToken(signingKey.Options, audience: "app:inventory"));

        var result = await AppTokenTestEndpoint.HandleAsync(httpContext, validator, CancellationToken.None);

        AssertStatusCode(result, StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task Authorization_helper_rejects_missing_procurement_permission()
    {
        using var signingKey = TestSigningKey.Create();
        var validator = CreateValidator(signingKey.Options);
        var httpContext = CreateHttpContext(IssueToken(signingKey.Options, permissions: ["procurement.create_request"]));

        var result = await ProcurementAuthorization.RequirePermissionAsync(
            httpContext,
            validator,
            ProcurementPermissions.View,
            CancellationToken.None);

        Assert.Equal(ProcurementAuthorizationStatus.Forbidden, result.Status);
        Assert.Equal(ProcurementPermissions.View, result.RequiredPermission);
    }

    private static ProcurementAppTokenValidator CreateValidator(
        AppTokenKeyOptions keyOptions,
        TimeSpan? clockSkew = null)
    {
        var jwksJson = JsonSerializer.Serialize(
            RsaSecurityKeyFactory.CreatePublicJwks(keyOptions),
            JsonSerializerOptions.Web);
        var httpClient = new HttpClient(new StaticResponseHandler(jwksJson));

        return new ProcurementAppTokenValidator(
            httpClient,
            Options.Create(new ProcurementAppTokenOptions
            {
                Issuer = "https://platform.local",
                Audience = "app:procurement",
                JwksUrl = "https://platform.local/.well-known/jwks.json",
                ClockSkew = clockSkew ?? TimeSpan.FromMinutes(1)
            }));
    }

    private static string IssueToken(
        AppTokenKeyOptions keyOptions,
        string audience = "app:procurement",
        DateTimeOffset? issuedAt = null,
        TimeSpan? expiresIn = null,
        IReadOnlyCollection<string>? permissions = null)
    {
        var issuer = new JwtAppTokenIssuer(new AppTokenIssuerOptions
        {
            Issuer = "https://platform.local",
            AudiencePrefix = "app:",
            Expiry = TimeSpan.FromMinutes(15),
            SigningKey = keyOptions
        });

        return issuer.IssueToken(new AppTokenIssueRequest(
            SubjectUserId: UserId,
            AppId: AppId,
            AppKey: "procurement",
            BusinessUnitId: BusinessUnitId,
            TeamIds: [TeamId],
            Permissions: permissions ??
            [
                "procurement.view",
                "procurement.create_request",
                "procurement.approve_request"
            ],
            Audience: audience,
            IssuedAt: issuedAt,
            ExpiresIn: expiresIn)).Token;
    }

    private static DefaultHttpContext CreateHttpContext(string? token)
    {
        var httpContext = new DefaultHttpContext
        {
            Response =
            {
                Body = new MemoryStream()
            }
        };

        if (!string.IsNullOrWhiteSpace(token))
        {
            httpContext.Request.Headers.Authorization = $"Bearer {token}";
        }

        return httpContext;
    }

    private static void AssertStatusCode(IResult result, int expectedStatusCode)
    {
        var statusCodeResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(expectedStatusCode, statusCodeResult.StatusCode ?? StatusCodes.Status200OK);
    }

    private sealed class StaticResponseHandler(string responseBody) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
            });
    }

    private sealed class TestSigningKey : IDisposable
    {
        private TestSigningKey(RSA rsa)
        {
            Rsa = rsa;
            Options = new AppTokenKeyOptions
            {
                KeyId = "test-key",
                PrivateKeyPem = rsa.ExportRSAPrivateKeyPem(),
                PublicKeyPem = rsa.ExportSubjectPublicKeyInfoPem()
            };
        }

        private RSA Rsa { get; }

        public AppTokenKeyOptions Options { get; }

        public static TestSigningKey Create() => new(RSA.Create(2048));

        public void Dispose() => Rsa.Dispose();
    }
}
