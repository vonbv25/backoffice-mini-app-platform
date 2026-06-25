using Microsoft.EntityFrameworkCore;
using Platform.Api.AppCatalog;
using Platform.Api.Apps;
using Platform.Api.Authentication;
using Platform.Api.AuditLogs;
using Platform.Api.Data;
using Platform.Auth;

namespace Platform.Api.AppTokens;

public sealed class AppTokenService(
    PlatformDbContext dbContext,
    IAppTokenIssuer appTokenIssuer,
    AuditLogService auditLogService,
    AppVisibilityService appVisibilityService)
{
    public async Task<AppTokenIssueResult> IssueAsync(
        Guid appId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var app = await dbContext.AppCatalogItems
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == appId && item.IsEnabled, cancellationToken);
        if (app is null)
        {
            return AppTokenIssueResult.AppNotFound();
        }

        var businessUnitIds = currentUser.BusinessUnits
            .Select(businessUnit => businessUnit.Id)
            .ToArray();
        if (businessUnitIds.Length == 0)
        {
            return AppTokenIssueResult.AppNotInstalledForUser();
        }

        var installations = (await appVisibilityService.ListVisibleInstallationsAsync(
                currentUser,
                appId,
                cancellationToken))
            .ToArray();
        if (installations.Length == 0)
        {
            return AppTokenIssueResult.AppNotInstalledForUser();
        }

        var selectedBusinessUnitId = currentUser.BusinessUnits
            .Select(businessUnit => businessUnit.Id)
            .First(businessUnitId => installations.Any(installation => installation.BusinessUnitId == businessUnitId));
        var installation = installations.Single(item => item.BusinessUnitId == selectedBusinessUnitId);
        var teamIds = currentUser.Teams
            .Where(team => team.BusinessUnitId == selectedBusinessUnitId)
            .Select(team => team.Id)
            .Distinct()
            .OrderBy(teamId => teamId)
            .ToArray();
        var permissionKeys = await dbContext.AppPermissions
            .AsNoTracking()
            .Where(permission => permission.AppCatalogItemId == appId)
            .OrderBy(permission => permission.PermissionKey)
            .Select(permission => permission.PermissionKey)
            .ToArrayAsync(cancellationToken);

        var issuedToken = appTokenIssuer.IssueToken(new AppTokenIssueRequest(
            SubjectUserId: currentUser.UserId,
            AppId: app.Id,
            AppKey: app.Slug,
            BusinessUnitId: selectedBusinessUnitId,
            TeamIds: teamIds,
            Permissions: permissionKeys));

        auditLogService.RecordAppTokenIssued(
            actorUserId: currentUser.UserId,
            businessUnitId: selectedBusinessUnitId,
            appCatalogItemId: app.Id,
            appInstallationId: installation.Id,
            appKey: app.Slug,
            tokenId: issuedToken.Claims.JwtId,
            audience: issuedToken.Claims.Audience,
            expiresAt: issuedToken.Claims.ExpiresAt,
            permissionKeys,
            occurredAt: issuedToken.Claims.IssuedAt);

        await dbContext.SaveChangesAsync(cancellationToken);

        return AppTokenIssueResult.Issued(new AppTokenIssueResponse(
            AccessToken: issuedToken.Token,
            TokenType: "Bearer",
            ExpiresAt: issuedToken.Claims.ExpiresAt,
            ExpiresInSeconds: (int)Math.Round((issuedToken.Claims.ExpiresAt - issuedToken.Claims.IssuedAt).TotalSeconds),
            AppId: app.Id,
            AppKey: app.Slug,
            BusinessUnitId: selectedBusinessUnitId,
            TeamIds: teamIds,
            Permissions: permissionKeys));
    }
}
