using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Platform.Api.AppCatalog;
using Platform.Api.Apps;
using Platform.Api.AppTokens;
using Platform.Api.Authentication;
using Platform.Api.AuditLogs;
using Platform.Api.Data;
using Platform.Api.Entities;
using Platform.Auth;

namespace Platform.Api.Tests.AppTokens;

public sealed class AppTokenServiceTests
{
    private static readonly Guid UserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000001");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherBusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000002");
    private static readonly Guid TeamId = Guid.Parse("03000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherTeamId = Guid.Parse("03000000-0000-0000-0000-000000000002");
    private static readonly Guid InstallationId = Guid.Parse("08000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task IssueAsync_issues_token_for_installed_app_and_writes_audit_metadata()
    {
        using var key = TestSigningKey.Create();
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext, key.Options);

        var result = await service.IssueAsync(AppId, CurrentUser(), CancellationToken.None);

        Assert.Equal(AppTokenIssueResultStatus.Issued, result.Status);
        Assert.NotNull(result.Token);
        Assert.Equal("Bearer", result.Token.TokenType);
        Assert.Equal(AppId, result.Token.AppId);
        Assert.Equal("procurement", result.Token.AppKey);
        Assert.Equal(BusinessUnitId, result.Token.BusinessUnitId);
        Assert.Equal([TeamId], result.Token.TeamIds);
        Assert.Equal(["procurement.approve_request", "procurement.create_request", "procurement.view"], result.Token.Permissions);
        Assert.True(result.Token.ExpiresInSeconds is > 0 and <= 900);

        var validation = CreateValidator(key.Options).ValidateToken(result.Token.AccessToken);
        Assert.True(validation.IsValid, validation.Error);
        Assert.NotNull(validation.Claims);
        Assert.Equal(UserId.ToString(), validation.Claims.Subject);
        Assert.Equal("app:procurement", validation.Claims.Audience);
        Assert.Equal(BusinessUnitId, validation.Claims.BusinessUnitId);
        Assert.Equal([TeamId], validation.Claims.TeamIds);

        var auditLog = Assert.Single(dbContext.AuditLogs);
        Assert.Equal(AuditLogService.TokenIssuedEventType, auditLog.EventType);
        Assert.Equal(UserId, auditLog.ActorUserId);
        Assert.Equal(BusinessUnitId, auditLog.BusinessUnitId);
        Assert.Equal(AppId, auditLog.AppCatalogItemId);
        Assert.Equal(InstallationId, auditLog.AppInstallationId);
        Assert.Contains("\"tokenId\"", auditLog.DetailsJson, StringComparison.Ordinal);
        Assert.DoesNotContain(result.Token.AccessToken, auditLog.DetailsJson, StringComparison.Ordinal);
        Assert.DoesNotContain("accessToken", auditLog.DetailsJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task IssueAsync_rejects_app_that_is_not_installed_for_current_user_business_unit()
    {
        using var key = TestSigningKey.Create();
        await using var dbContext = CreateDbContext();
        SeedCatalogItem(dbContext);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext, key.Options);

        var result = await service.IssueAsync(AppId, CurrentUser(), CancellationToken.None);

        Assert.Equal(AppTokenIssueResultStatus.AppNotInstalledForUser, result.Status);
        Assert.Null(result.Token);
        Assert.Empty(dbContext.AuditLogs);
    }

    [Fact]
    public async Task IssueAsync_rejects_installed_app_that_is_not_visible_to_current_user()
    {
        using var key = TestSigningKey.Create();
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        dbContext.Roles.Add(new Role
        {
            Id = Guid.Parse("05000000-0000-0000-0000-000000000001"),
            Name = "Admin",
            Description = "Admin role"
        });
        dbContext.AppVisibilityScopes.Add(new AppVisibilityScope
        {
            Id = Guid.NewGuid(),
            AppInstallationId = InstallationId,
            ScopeType = AppVisibilityScopeTypes.Role,
            ScopeId = Guid.Parse("05000000-0000-0000-0000-000000000001")
        });
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext, key.Options);

        var result = await service.IssueAsync(AppId, CurrentUser(), CancellationToken.None);

        Assert.Equal(AppTokenIssueResultStatus.AppNotInstalledForUser, result.Status);
        Assert.Null(result.Token);
        Assert.Empty(dbContext.AuditLogs);
    }

    [Fact]
    public async Task IssueAsync_does_not_put_signing_material_or_secrets_in_claims()
    {
        using var key = TestSigningKey.Create();
        await using var dbContext = CreateDbContext();
        SeedInstalledProcurementApp(dbContext);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext, key.Options);

        var result = await service.IssueAsync(AppId, CurrentUser(), CancellationToken.None);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token!.AccessToken);

        Assert.DoesNotContain(jwt.Claims, claim =>
            claim.Type.Contains("private", StringComparison.OrdinalIgnoreCase)
            || claim.Type.Contains("public", StringComparison.OrdinalIgnoreCase)
            || claim.Type.Contains("secret", StringComparison.OrdinalIgnoreCase)
            || claim.Type.Contains("signing", StringComparison.OrdinalIgnoreCase)
            || claim.Value.Contains("BEGIN", StringComparison.OrdinalIgnoreCase));
    }

    private static AppTokenService CreateService(
        PlatformDbContext dbContext,
        AppTokenKeyOptions keyOptions) =>
        new(
            dbContext,
            new JwtAppTokenIssuer(new AppTokenIssuerOptions
            {
                Issuer = "https://platform.local",
                AudiencePrefix = "app:",
                Expiry = TimeSpan.FromMinutes(15),
                SigningKey = keyOptions
            }),
            new AuditLogService(dbContext),
            new AppVisibilityService(dbContext));

    private static JwtAppTokenValidator CreateValidator(AppTokenKeyOptions keyOptions) =>
        new(new AppTokenValidationOptions
        {
            Issuer = "https://platform.local",
            Audiences = ["app:procurement"],
            SigningKeys = [keyOptions],
            ClockSkew = TimeSpan.FromSeconds(5)
        });

    private static PlatformDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static CurrentUserContext CurrentUser() =>
        new(
            UserId,
            "user@local.backoffice",
            "Local User",
            BusinessUnits:
            [
                new BusinessUnitContext(BusinessUnitId, "CORP", "Corporate Services")
            ],
            Teams:
            [
                new TeamContext(TeamId, "Operations", BusinessUnitId, "CORP", "Corporate Services"),
                new TeamContext(OtherTeamId, "Shared Services", OtherBusinessUnitId, "OTHER", "Other Unit")
            ],
            Roles: ["User"],
            Permissions: ["platform.access"]);

    private static void SeedInstalledProcurementApp(PlatformDbContext dbContext)
    {
        SeedCatalogItem(dbContext);

        dbContext.AppInstallations.Add(new AppInstallation
        {
            Id = InstallationId,
            AppCatalogItemId = AppId,
            BusinessUnitId = BusinessUnitId,
            InstalledByUserId = UserId,
            AppKey = "procurement",
            AppName = "Procurement",
            AppVersion = "1.0.0",
            LaunchUrl = "http://127.0.0.1:5174",
            Status = AppInstallationStatuses.Installed,
            InstalledAt = DateTimeOffset.UtcNow
        });

        dbContext.AppPermissions.AddRange(
            Permission("procurement.view"),
            Permission("procurement.create_request"),
            Permission("procurement.approve_request"));
    }

    private static void SeedCatalogItem(PlatformDbContext dbContext)
    {
        dbContext.AppCatalogItems.Add(new AppCatalogItem
        {
            Id = AppId,
            Slug = "procurement",
            Name = "Procurement",
            Description = "Manage purchase requests.",
            Publisher = "Backoffice Platform",
            Category = "Operations",
            Version = "1.0.0",
            ManifestUrl = "http://localhost:54319/.well-known/miniapp-manifest.json",
            RemoteEntryUrl = "http://127.0.0.1:5174/remoteEntry.js",
            ModuleScope = "procurement",
            ExposedModule = "./App",
            IsEnabled = true
        });
    }

    private static AppPermission Permission(string permissionKey) =>
        new()
        {
            Id = Guid.NewGuid(),
            AppCatalogItemId = AppId,
            AppKey = "procurement",
            PermissionKey = permissionKey
        };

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

        public RSA Rsa { get; }

        public AppTokenKeyOptions Options { get; }

        public static TestSigningKey Create() => new(RSA.Create(2048));

        public void Dispose() => Rsa.Dispose();
    }
}
