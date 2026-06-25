using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Platform.Auth;
using Procurement.Api.Authentication;
using Procurement.Api.Data;
using Procurement.Api.PurchaseRequests;

namespace Procurement.Api.Tests.PurchaseRequests;

public sealed class PurchaseRequestEndpointTests
{
    private static readonly Guid UserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000001");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Create_endpoint_rejects_token_without_create_permission()
    {
        using var signingKey = TestSigningKey.Create();
        await using var dbContext = CreateDbContext();
        var validator = CreateValidator(signingKey.Options);
        var httpContext = CreateHttpContext(IssueToken(
            signingKey.Options,
            permissions: ["procurement.view"]));

        var result = await PurchaseRequestEndpoints.CreateAsync(
            CreateRequest(),
            httpContext,
            validator,
            new PurchaseRequestService(dbContext),
            CancellationToken.None);

        AssertStatusCode(result, StatusCodes.Status403Forbidden);
        Assert.Empty(dbContext.PurchaseRequests);
    }

    [Fact]
    public async Task Approve_endpoint_rejects_token_without_approve_permission()
    {
        using var signingKey = TestSigningKey.Create();
        await using var dbContext = CreateDbContext();
        var service = new PurchaseRequestService(dbContext);
        var request = await CreateSubmittedRequestAsync(service);
        var validator = CreateValidator(signingKey.Options);
        var httpContext = CreateHttpContext(IssueToken(
            signingKey.Options,
            permissions: ["procurement.view", "procurement.create_request"]));

        var result = await PurchaseRequestEndpoints.ApproveAsync(
            request.Id,
            new PurchaseRequestDecisionRequest("Approved"),
            httpContext,
            validator,
            service,
            CancellationToken.None);

        AssertStatusCode(result, StatusCodes.Status403Forbidden);
    }

    private static async Task<PurchaseRequestResponse> CreateSubmittedRequestAsync(PurchaseRequestService service)
    {
        var context = new ProcurementAppTokenContext(
            UserId,
            AppId,
            "procurement",
            BusinessUnitId,
            TeamIds: [],
            Permissions:
            [
                "procurement.view",
                "procurement.create_request",
                "procurement.approve_request"
            ]);
        var created = await service.CreateAsync(CreateRequest(), context, CancellationToken.None);
        var submitted = await service.SubmitAsync(created.PurchaseRequest!.Id, context, CancellationToken.None);

        return submitted.PurchaseRequest!;
    }

    private static CreatePurchaseRequestRequest CreateRequest() =>
        new(
            "Laptop replacement",
            null,
            [
                new CreatePurchaseRequestItemRequest(
                    "Laptop",
                    Quantity: 1,
                    UnitPrice: 1250,
                    Currency: "USD")
            ]);

    private static ProcurementAppTokenValidator CreateValidator(AppTokenKeyOptions keyOptions)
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
            AppKey: "procurement",
            BusinessUnitId: BusinessUnitId,
            TeamIds: [],
            Permissions: permissions,
            Audience: "app:procurement")).Token;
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

    private static ProcurementDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<ProcurementDbContext>()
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
