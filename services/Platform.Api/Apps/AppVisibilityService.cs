using Microsoft.EntityFrameworkCore;
using Platform.Api.AppCatalog;
using Platform.Api.Authentication;
using Platform.Api.Data;
using Platform.Api.Entities;

namespace Platform.Api.Apps;

public sealed class AppVisibilityService(PlatformDbContext dbContext)
{
    public async Task<IReadOnlyCollection<AppInstallation>> ListVisibleInstallationsAsync(
        CurrentUserContext currentUser,
        Guid? appId,
        CancellationToken cancellationToken)
    {
        var businessUnitIds = currentUser.BusinessUnits
            .Select(businessUnit => businessUnit.Id)
            .ToHashSet();
        if (businessUnitIds.Count == 0)
        {
            return [];
        }

        var roleIds = await GetCurrentRoleIdsAsync(currentUser, cancellationToken);
        var teamIds = currentUser.Teams
            .Select(team => team.Id)
            .ToHashSet();

        var query = dbContext.AppInstallations
            .AsNoTracking()
            .Include(installation => installation.AppCatalogItem)
            .Include(installation => installation.VisibilityScopes)
            .Where(installation =>
                businessUnitIds.Contains(installation.BusinessUnitId)
                && installation.Status == AppInstallationStatuses.Installed
                && installation.AppCatalogItem != null
                && installation.AppCatalogItem.IsEnabled);

        if (appId is not null)
        {
            query = query.Where(installation => installation.AppCatalogItemId == appId.Value);
        }

        var installations = await query.ToArrayAsync(cancellationToken);

        return installations
            .Where(installation => IsVisibleToCurrentUser(installation, businessUnitIds, roleIds, teamIds))
            .ToArray();
    }

    public async Task<bool> IsAppVisibleToCurrentUserAsync(
        Guid appId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken) =>
        (await ListVisibleInstallationsAsync(currentUser, appId, cancellationToken)).Count > 0;

    public async Task<IReadOnlyCollection<AppVisibilityScopeResponse>> ToResponsesAsync(
        IReadOnlyCollection<AppVisibilityScope> scopes,
        CancellationToken cancellationToken)
    {
        if (scopes.Count == 0)
        {
            return [];
        }

        var businessUnitIds = scopes
            .Where(scope => scope.ScopeType == AppVisibilityScopeTypes.BusinessUnit)
            .Select(scope => scope.ScopeId)
            .Distinct()
            .ToArray();
        var roleIds = scopes
            .Where(scope => scope.ScopeType == AppVisibilityScopeTypes.Role)
            .Select(scope => scope.ScopeId)
            .Distinct()
            .ToArray();
        var teamIds = scopes
            .Where(scope => scope.ScopeType == AppVisibilityScopeTypes.Team)
            .Select(scope => scope.ScopeId)
            .Distinct()
            .ToArray();

        var businessUnits = await dbContext.BusinessUnits
            .AsNoTracking()
            .Where(item => businessUnitIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var roles = await dbContext.Roles
            .AsNoTracking()
            .Where(item => roleIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var teams = await dbContext.Teams
            .AsNoTracking()
            .Where(item => teamIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);

        return scopes
            .OrderBy(scope => scope.ScopeType, StringComparer.Ordinal)
            .ThenBy(scope => scope.ScopeId)
            .Select(scope => new AppVisibilityScopeResponse(
                scope.ScopeType,
                scope.ScopeId,
                ResolveDisplayName(scope, businessUnits, roles, teams)))
            .ToArray();
    }

    private async Task<HashSet<Guid>> GetCurrentRoleIdsAsync(
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        if (currentUser.Roles.Count == 0)
        {
            return [];
        }

        return await dbContext.Roles
            .AsNoTracking()
            .Where(role => currentUser.Roles.Contains(role.Name))
            .Select(role => role.Id)
            .ToHashSetAsync(cancellationToken);
    }

    private static bool IsVisibleToCurrentUser(
        AppInstallation installation,
        IReadOnlySet<Guid> businessUnitIds,
        IReadOnlySet<Guid> roleIds,
        IReadOnlySet<Guid> teamIds)
    {
        if (installation.VisibilityScopes.Count == 0)
        {
            return businessUnitIds.Contains(installation.BusinessUnitId);
        }

        return installation.VisibilityScopes.Any(scope =>
            scope.ScopeType switch
            {
                AppVisibilityScopeTypes.BusinessUnit => businessUnitIds.Contains(scope.ScopeId),
                AppVisibilityScopeTypes.Role => roleIds.Contains(scope.ScopeId),
                AppVisibilityScopeTypes.Team => teamIds.Contains(scope.ScopeId),
                _ => false
            });
    }

    private static string ResolveDisplayName(
        AppVisibilityScope scope,
        IReadOnlyDictionary<Guid, string> businessUnits,
        IReadOnlyDictionary<Guid, string> roles,
        IReadOnlyDictionary<Guid, string> teams) =>
        scope.ScopeType switch
        {
            AppVisibilityScopeTypes.BusinessUnit => businessUnits.GetValueOrDefault(scope.ScopeId, "Unknown business unit"),
            AppVisibilityScopeTypes.Role => roles.GetValueOrDefault(scope.ScopeId, "Unknown role"),
            AppVisibilityScopeTypes.Team => teams.GetValueOrDefault(scope.ScopeId, "Unknown team"),
            _ => "Unknown scope"
        };
}
