using Microsoft.EntityFrameworkCore;
using Platform.Api.Apps;
using Platform.Api.Data;
using Platform.Api.Entities;

namespace Platform.Api.AppInstallations;

public sealed class AdminAppVisibilityService(
    PlatformDbContext dbContext,
    AppVisibilityService appVisibilityService)
{
    public async Task<AppVisibilityScopeUpdateResult> UpdateAsync(
        Guid installationId,
        UpdateAppVisibilityScopesRequest request,
        CancellationToken cancellationToken)
    {
        var installation = await dbContext.AppInstallations
            .Include(item => item.VisibilityScopes)
            .SingleOrDefaultAsync(item => item.Id == installationId, cancellationToken);
        if (installation is null)
        {
            return AppVisibilityScopeUpdateResult.InstallationNotFound();
        }

        var resolution = await ResolveScopesAsync(installation, request, cancellationToken);
        if (resolution.Errors.Count > 0)
        {
            return AppVisibilityScopeUpdateResult.Invalid(resolution.Errors);
        }

        dbContext.AppVisibilityScopes.RemoveRange(installation.VisibilityScopes);

        foreach (var scope in resolution.Scopes)
        {
            dbContext.AppVisibilityScopes.Add(new AppVisibilityScope
            {
                Id = Guid.NewGuid(),
                AppInstallationId = installation.Id,
                ScopeType = scope.ScopeType,
                ScopeId = scope.ScopeId
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var updatedScopes = await dbContext.AppVisibilityScopes
            .AsNoTracking()
            .Where(scope => scope.AppInstallationId == installation.Id)
            .ToArrayAsync(cancellationToken);

        return AppVisibilityScopeUpdateResult.Updated(new AppVisibilityScopesResponse(
            AppInstallationId: installation.Id,
            AppId: installation.AppCatalogItemId,
            BusinessUnitId: installation.BusinessUnitId,
            VisibilityScopes: await appVisibilityService.ToResponsesAsync(updatedScopes, cancellationToken)));
    }

    private async Task<ResolvedVisibilityScopes> ResolveScopesAsync(
        AppInstallation installation,
        UpdateAppVisibilityScopesRequest request,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.Scopes.Count == 0)
        {
            errors["scopes"] = ["At least one visibility scope is required."];
            return new ResolvedVisibilityScopes([], errors);
        }

        var scopes = new List<ResolvedVisibilityScope>();
        var seenScopes = new HashSet<(string ScopeType, Guid ScopeId)>();
        var index = 0;
        foreach (var requestedScope in request.Scopes)
        {
            var fieldPrefix = $"scopes[{index}]";
            index++;

            if (!AppVisibilityScopeTypes.IsValid(requestedScope.ScopeType))
            {
                errors[$"{fieldPrefix}.scopeType"] =
                [
                    $"scopeType must be one of {AppVisibilityScopeTypes.BusinessUnit}, {AppVisibilityScopeTypes.Role}, or {AppVisibilityScopeTypes.Team}."
                ];
                continue;
            }

            var scopeId = await ResolveScopeIdAsync(installation, requestedScope, fieldPrefix, errors, cancellationToken);
            if (scopeId is null)
            {
                continue;
            }

            if (seenScopes.Add((requestedScope.ScopeType, scopeId.Value)))
            {
                scopes.Add(new ResolvedVisibilityScope(requestedScope.ScopeType, scopeId.Value));
            }
        }

        return new ResolvedVisibilityScopes(scopes, errors);
    }

    private async Task<Guid?> ResolveScopeIdAsync(
        AppInstallation installation,
        AppVisibilityScopeRequest requestedScope,
        string fieldPrefix,
        IDictionary<string, string[]> errors,
        CancellationToken cancellationToken)
    {
        return requestedScope.ScopeType switch
        {
            AppVisibilityScopeTypes.BusinessUnit =>
                ResolveBusinessUnitScope(installation, requestedScope, fieldPrefix, errors),
            AppVisibilityScopeTypes.Role =>
                await ResolveRoleScopeAsync(requestedScope, fieldPrefix, errors, cancellationToken),
            AppVisibilityScopeTypes.Team =>
                await ResolveTeamScopeAsync(installation, requestedScope, fieldPrefix, errors, cancellationToken),
            _ => null
        };
    }

    private static Guid? ResolveBusinessUnitScope(
        AppInstallation installation,
        AppVisibilityScopeRequest requestedScope,
        string fieldPrefix,
        IDictionary<string, string[]> errors)
    {
        if (requestedScope.ScopeId is null)
        {
            errors[$"{fieldPrefix}.scopeId"] = ["scopeId is required for business unit scopes."];
            return null;
        }

        if (requestedScope.ScopeId.Value != installation.BusinessUnitId)
        {
            errors[$"{fieldPrefix}.scopeId"] =
            [
                "Business unit visibility must match the installation business unit."
            ];
            return null;
        }

        return requestedScope.ScopeId.Value;
    }

    private async Task<Guid?> ResolveRoleScopeAsync(
        AppVisibilityScopeRequest requestedScope,
        string fieldPrefix,
        IDictionary<string, string[]> errors,
        CancellationToken cancellationToken)
    {
        if (requestedScope.ScopeId is not null)
        {
            var roleExists = await dbContext.Roles
                .AsNoTracking()
                .AnyAsync(role => role.Id == requestedScope.ScopeId.Value, cancellationToken);
            if (!roleExists)
            {
                errors[$"{fieldPrefix}.scopeId"] = ["Role scopeId does not match an existing role."];
                return null;
            }

            return requestedScope.ScopeId.Value;
        }

        if (string.IsNullOrWhiteSpace(requestedScope.ScopeName))
        {
            errors[$"{fieldPrefix}.scopeName"] = ["scopeName is required when role scopeId is not provided."];
            return null;
        }

        var role = await dbContext.Roles
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Name == requestedScope.ScopeName.Trim(), cancellationToken);
        if (role is null)
        {
            errors[$"{fieldPrefix}.scopeName"] = ["Role scopeName does not match an existing role."];
            return null;
        }

        return role.Id;
    }

    private async Task<Guid?> ResolveTeamScopeAsync(
        AppInstallation installation,
        AppVisibilityScopeRequest requestedScope,
        string fieldPrefix,
        IDictionary<string, string[]> errors,
        CancellationToken cancellationToken)
    {
        if (requestedScope.ScopeId is null)
        {
            errors[$"{fieldPrefix}.scopeId"] = ["scopeId is required for team scopes."];
            return null;
        }

        var team = await dbContext.Teams
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == requestedScope.ScopeId.Value, cancellationToken);
        if (team is null)
        {
            errors[$"{fieldPrefix}.scopeId"] = ["Team scopeId does not match an existing team."];
            return null;
        }

        if (team.BusinessUnitId != installation.BusinessUnitId)
        {
            errors[$"{fieldPrefix}.scopeId"] = ["Team visibility must belong to the installation business unit."];
            return null;
        }

        return team.Id;
    }

    private sealed record ResolvedVisibilityScope(string ScopeType, Guid ScopeId);

    private sealed record ResolvedVisibilityScopes(
        IReadOnlyCollection<ResolvedVisibilityScope> Scopes,
        IReadOnlyDictionary<string, string[]> Errors);
}
