using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Platform.Api.Authorization;
using Platform.Api.Data;

namespace Platform.Api.Authentication;

public sealed class DevelopmentUserContextResolver(
    IOptions<DevelopmentAuthenticationOptions> options,
    PlatformDbContext dbContext) : ICurrentUserContextResolver
{
    public async Task<CurrentUserContextResolution> ResolveAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var developmentAuthentication = options.Value;
        if (!developmentAuthentication.Enabled)
        {
            return CurrentUserContextResolution.Failure(
                CurrentUserContextResolutionStatus.DevelopmentAuthenticationDisabled,
                title: "Development authentication is disabled.",
                detail: "Enable Authentication:Development:Enabled for local development. Production OIDC is not implemented yet.");
        }

        var headerName = string.IsNullOrWhiteSpace(developmentAuthentication.UserEmailHeaderName)
            ? "X-Dev-User-Email"
            : developmentAuthentication.UserEmailHeaderName;
        var selectedEmail = httpContext.Request.Headers[headerName].FirstOrDefault()?.Trim();

        if (string.IsNullOrWhiteSpace(selectedEmail))
        {
            return CurrentUserContextResolution.Failure(
                CurrentUserContextResolutionStatus.MissingDevelopmentUserHeader,
                title: "Development user header is required.",
                detail: $"Set the {headerName} request header to a platform user email.");
        }

        var user = await dbContext.Users
            .AsNoTracking()
            .Include(item => item.TeamMemberships)
            .ThenInclude(item => item.Team)
            .ThenInclude(item => item!.BusinessUnit)
            .Include(item => item.UserRoles)
            .ThenInclude(item => item.Role)
            .Include(item => item.TenantAdminAssignments)
            .SingleOrDefaultAsync(item => item.Email == selectedEmail, cancellationToken);

        if (user is null)
        {
            return CurrentUserContextResolution.Failure(
                CurrentUserContextResolutionStatus.UnknownDevelopmentUser,
                title: "Development user was not found.",
                detail: $"No platform user exists with email '{selectedEmail}'.");
        }

        var teams = user.TeamMemberships
            .Where(item => item.Team?.BusinessUnit is not null)
            .Select(item => new TeamContext(
                Id: item.Team!.Id,
                Name: item.Team.Name,
                BusinessUnitId: item.Team.BusinessUnit!.Id,
                BusinessUnitCode: item.Team.BusinessUnit.Code,
                BusinessUnitName: item.Team.BusinessUnit.Name))
            .OrderBy(item => item.BusinessUnitCode, StringComparer.Ordinal)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .ToArray();

        var businessUnits = teams
            .Select(item => new BusinessUnitContext(
                Id: item.BusinessUnitId,
                Code: item.BusinessUnitCode,
                Name: item.BusinessUnitName))
            .DistinctBy(item => item.Id)
            .OrderBy(item => item.Code, StringComparer.Ordinal)
            .ToArray();

        var roles = user.UserRoles
            .Where(item => item.Role is not null)
            .Select(item => item.Role!.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var permissions = PlatformRolePermissions.GetPermissions(roles);
        var tenantAdminBusinessUnitIds = user.TenantAdminAssignments
            .Select(item => item.BusinessUnitId)
            .Distinct()
            .OrderBy(item => item)
            .ToArray();

        return CurrentUserContextResolution.Success(new CurrentUserContext(
            UserId: user.Id,
            Email: user.Email,
            DisplayName: user.DisplayName,
            BusinessUnits: businessUnits,
            Teams: teams,
            TenantAdminBusinessUnitIds: tenantAdminBusinessUnitIds,
            Roles: roles,
            Permissions: permissions));
    }
}
