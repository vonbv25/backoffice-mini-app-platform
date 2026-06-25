using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DocumentTracking.Api.Authentication;
using DocumentTracking.Api.Data;
using DocumentTracking.Api.Documents;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Platform.Auth;

namespace DocumentTracking.Api.Tests.Documents;

public sealed class DocumentEndpointTests
{
    private static readonly Guid UserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000002");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Create_endpoint_rejects_token_without_create_permission()
    {
        using var signingKey = TestSigningKey.Create();
        await using var dbContext = CreateDbContext();
        var result = await DocumentEndpoints.CreateAsync(
            new CreateDocumentRequest("Policy update", null, "Policy", null, null),
            CreateHttpContext(IssueToken(signingKey.Options, permissions: ["document_tracking.view"])),
            CreateValidator(signingKey.Options),
            new DocumentService(dbContext),
            CancellationToken.None);

        AssertStatusCode(result, StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task List_endpoint_rejects_missing_token()
    {
        using var signingKey = TestSigningKey.Create();
        await using var dbContext = CreateDbContext();
        var result = await DocumentEndpoints.ListAsync(
            new DefaultHttpContext { Response = { Body = new MemoryStream() } },
            CreateValidator(signingKey.Options),
            new DocumentService(dbContext),
            CancellationToken.None);

        AssertStatusCode(result, StatusCodes.Status401Unauthorized);
    }

    private static DocumentTrackingAppTokenValidator CreateValidator(AppTokenKeyOptions keyOptions)
    {
        var jwksJson = JsonSerializer.Serialize(
            RsaSecurityKeyFactory.CreatePublicJwks(keyOptions),
            JsonSerializerOptions.Web);
        var httpClient = new HttpClient(new StaticResponseHandler(jwksJson));

        return new DocumentTrackingAppTokenValidator(
            httpClient,
            Options.Create(new DocumentTrackingAppTokenOptions
            {
                Issuer = "https://platform.local",
                Audience = "app:document-tracking",
                JwksUrl = "https://platform.local/.well-known/jwks.json",
                ClockSkew = TimeSpan.Zero
            }));
    }

    private static string IssueToken(
        AppTokenKeyOptions keyOptions,
        IReadOnlyCollection<string> permissions)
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
            AppKey: "document-tracking",
            BusinessUnitId: BusinessUnitId,
            TeamIds: [],
            Permissions: permissions,
            Audience: "app:document-tracking")).Token;
    }

    private static DefaultHttpContext CreateHttpContext(string token)
    {
        var httpContext = new DefaultHttpContext
        {
            Response =
            {
                Body = new MemoryStream()
            }
        };
        httpContext.Request.Headers.Authorization = $"Bearer {token}";

        return httpContext;
    }

    private static DocumentTrackingDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<DocumentTrackingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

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
