using Microsoft.EntityFrameworkCore;
using Platform.Api.Apps;
using Platform.Api.Authentication;
using Platform.Api.Data;
using Platform.Api.Workspaces;

namespace Platform.Api.Widgets;

public sealed class PlatformInsightsService(
    PlatformDbContext dbContext,
    WidgetLibraryService widgetLibraryService)
{
    public async Task<PlatformInsightsResponse> GetAsync(
        CurrentUserContext currentUser,
        Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var businessUnitIds = currentUser.BusinessUnits.Select(unit => unit.Id).ToArray();
        var teamIds = currentUser.Teams.Select(team => team.Id).ToArray();

        var myAppsCount = await dbContext.UserAppPreferences
            .AsNoTracking()
            .CountAsync(preference =>
                preference.UserId == currentUser.UserId
                && preference.Status == UserAppPreferenceStatuses.Added,
                cancellationToken);
        var accessibleWorkspaceQuery = dbContext.Workspaces
            .AsNoTracking()
            .Where(workspace =>
                workspace.OwnerUserId == currentUser.UserId
                || workspace.Shares.Any(share =>
                    (share.TargetType == WorkspaceShareTargetTypes.BusinessUnit && businessUnitIds.Contains(share.TargetId))
                    || (share.TargetType == WorkspaceShareTargetTypes.Team && teamIds.Contains(share.TargetId))));
        var workspaceCount = await accessibleWorkspaceQuery.CountAsync(cancellationToken);
        var sharedWorkspaceCount = await accessibleWorkspaceQuery
            .CountAsync(workspace => workspace.OwnerUserId != currentUser.UserId, cancellationToken);
        var availableWidgetCount = (await widgetLibraryService.ListAsync(currentUser, cancellationToken)).Count;
        var currentWorkspaceWidgetCount = 0;

        if (workspaceId is not null)
        {
            currentWorkspaceWidgetCount = await accessibleWorkspaceQuery
                .Where(workspace => workspace.Id == workspaceId.Value)
                .Select(workspace => workspace.Widgets.Count)
                .SingleOrDefaultAsync(cancellationToken);
        }

        return new PlatformInsightsResponse(
            myAppsCount,
            workspaceCount,
            sharedWorkspaceCount,
            availableWidgetCount,
            currentWorkspaceWidgetCount,
            DateTimeOffset.UtcNow);
    }
}
