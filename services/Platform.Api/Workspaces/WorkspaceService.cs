using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Platform.Api.Authentication;
using Platform.Api.AuditLogs;
using Platform.Api.Data;
using Platform.Api.Entities;
using Platform.Api.Widgets;

namespace Platform.Api.Workspaces;

public sealed class WorkspaceService(
    PlatformDbContext dbContext,
    WidgetLibraryService widgetLibraryService,
    AuditLogService auditLogService)
{
    private const int MaximumGridWidth = 12;
    private const int MaximumGridHeight = 100;

    public async Task<WorkspaceResult> ListAsync(
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var businessUnitIds = currentUser.BusinessUnits.Select(unit => unit.Id).ToArray();
        var teamIds = currentUser.Teams.Select(team => team.Id).ToArray();
        var query = WorkspaceQuery()
            .Where(workspace =>
                workspace.OwnerUserId == currentUser.UserId
                || workspace.Shares.Any(share =>
                    (share.TargetType == WorkspaceShareTargetTypes.BusinessUnit && businessUnitIds.Contains(share.TargetId))
                    || (share.TargetType == WorkspaceShareTargetTypes.Team && teamIds.Contains(share.TargetId))));
        var workspaces = dbContext.Database.IsSqlite()
            ? (await query.ToArrayAsync(cancellationToken))
                .OrderByDescending(workspace => workspace.UpdatedAt)
                .ThenBy(workspace => workspace.Name, StringComparer.Ordinal)
                .ToArray()
            : await query
                .OrderByDescending(workspace => workspace.UpdatedAt)
                .ThenBy(workspace => workspace.Name)
                .ToArrayAsync(cancellationToken);

        var responses = await ToResponsesAsync(workspaces, currentUser, cancellationToken);

        return WorkspaceResult.Listed(responses);
    }

    public async Task<WorkspaceResult> CreateAsync(
        CreateWorkspaceRequest request,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var errors = ValidateWorkspaceRequest(request, currentUser);
        if (errors.Count > 0)
        {
            return WorkspaceResult.Invalid(errors);
        }

        var workspace = new Workspace
        {
            Id = Guid.NewGuid(),
            OwnerUserId = currentUser.UserId,
            BusinessUnitId = request.BusinessUnitId ?? currentUser.BusinessUnits.First().Id,
            Name = request.Name!.Trim()
        };

        dbContext.Workspaces.Add(workspace);
        await dbContext.SaveChangesAsync(cancellationToken);

        var created = await LoadWorkspaceAsync(workspace.Id, cancellationToken);
        return WorkspaceResult.Found((await ToResponsesAsync([created!], currentUser, cancellationToken)).Single());
    }

    public async Task<WorkspaceResult> GetAsync(
        Guid workspaceId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var workspace = await LoadWorkspaceAsync(workspaceId, cancellationToken);
        if (workspace is null)
        {
            return WorkspaceResult.NotFound();
        }

        if (!CanView(workspace, currentUser))
        {
            return WorkspaceResult.Forbidden();
        }

        return WorkspaceResult.Found((await ToResponsesAsync([workspace], currentUser, cancellationToken)).Single());
    }

    public async Task<WorkspaceResult> GetHomeAsync(
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var preference = await dbContext.UserWorkspacePreferences
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == currentUser.UserId, cancellationToken);
        if (preference?.HomeWorkspaceId is null)
        {
            return WorkspaceResult.NotFound();
        }

        var workspace = await LoadWorkspaceAsync(preference.HomeWorkspaceId.Value, cancellationToken);
        if (workspace is null || !CanView(workspace, currentUser))
        {
            return WorkspaceResult.NotFound();
        }

        return WorkspaceResult.Found((await ToResponsesAsync([workspace], currentUser, cancellationToken)).Single());
    }

    public async Task<WorkspaceResult> SetHomeAsync(
        Guid workspaceId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var workspace = await LoadWorkspaceAsync(workspaceId, cancellationToken);
        if (workspace is null)
        {
            return WorkspaceResult.NotFound();
        }

        if (!CanView(workspace, currentUser))
        {
            return WorkspaceResult.Forbidden();
        }

        var preference = await dbContext.UserWorkspacePreferences
            .SingleOrDefaultAsync(item => item.UserId == currentUser.UserId, cancellationToken);
        if (preference is null)
        {
            preference = new UserWorkspacePreference
            {
                Id = Guid.NewGuid(),
                UserId = currentUser.UserId
            };
            dbContext.UserWorkspacePreferences.Add(preference);
        }

        preference.HomeWorkspaceId = workspaceId;
        await dbContext.SaveChangesAsync(cancellationToken);

        var updated = await LoadWorkspaceAsync(workspaceId, cancellationToken);
        return WorkspaceResult.Found((await ToResponsesAsync([updated!], currentUser, cancellationToken)).Single());
    }

    public async Task<WorkspaceResult> UpdateAsync(
        Guid workspaceId,
        UpdateWorkspaceRequest request,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var workspace = await dbContext.Workspaces
            .Include(item => item.Shares)
            .SingleOrDefaultAsync(item => item.Id == workspaceId, cancellationToken);
        if (workspace is null)
        {
            return WorkspaceResult.NotFound();
        }

        if (!CanEdit(workspace, currentUser))
        {
            return WorkspaceResult.Forbidden();
        }

        var errors = ValidateWorkspaceName(request.Name);
        if (errors.Count > 0)
        {
            return WorkspaceResult.Invalid(errors);
        }

        workspace.Name = request.Name!.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);

        var updated = await LoadWorkspaceAsync(workspace.Id, cancellationToken);
        return WorkspaceResult.Found((await ToResponsesAsync([updated!], currentUser, cancellationToken)).Single());
    }

    public async Task<WorkspaceResult> DeleteAsync(
        Guid workspaceId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var workspace = await dbContext.Workspaces
            .SingleOrDefaultAsync(item => item.Id == workspaceId, cancellationToken);
        if (workspace is null)
        {
            return WorkspaceResult.NotFound();
        }

        if (workspace.OwnerUserId != currentUser.UserId)
        {
            return WorkspaceResult.Forbidden();
        }

        auditLogService.RecordWorkspaceDeleted(
            currentUser.UserId,
            workspace.BusinessUnitId,
            workspace.Id,
            workspace.Name,
            DateTimeOffset.UtcNow);
        dbContext.Workspaces.Remove(workspace);
        await dbContext.SaveChangesAsync(cancellationToken);

        return WorkspaceResult.Found(ToDeletedResponse(workspace));
    }

    public async Task<WorkspaceResult> ShareAsync(
        Guid workspaceId,
        ShareWorkspaceRequest request,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var workspace = await dbContext.Workspaces
            .Include(item => item.Shares)
            .SingleOrDefaultAsync(item => item.Id == workspaceId, cancellationToken);
        if (workspace is null)
        {
            return WorkspaceResult.NotFound();
        }

        if (workspace.OwnerUserId != currentUser.UserId)
        {
            return WorkspaceResult.Forbidden();
        }

        var errors = ValidateShareRequest(request);
        var targetName = string.Empty;
        if (errors.Count == 0)
        {
            var validation = await ValidateShareTargetAsync(
                workspace.BusinessUnitId,
                request.TargetType!.Trim(),
                request.TargetId,
                cancellationToken);
            if (!validation.IsValid)
            {
                errors[validation.Field] = [validation.Message];
            }
            else
            {
                targetName = validation.TargetName;
            }
        }

        if (errors.Count > 0)
        {
            return WorkspaceResult.Invalid(errors);
        }

        var share = workspace.Shares.SingleOrDefault(item =>
            item.TargetType == request.TargetType!.Trim()
            && item.TargetId == request.TargetId);
        if (share is null)
        {
            share = new WorkspaceShare
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspace.Id,
                TargetType = request.TargetType!.Trim(),
                TargetId = request.TargetId,
                AccessLevel = request.AccessLevel!.Trim()
            };
            dbContext.WorkspaceShares.Add(share);
        }
        else
        {
            share.AccessLevel = request.AccessLevel!.Trim();
        }

        auditLogService.RecordWorkspaceShared(
            currentUser.UserId,
            workspace.BusinessUnitId,
            workspace.Id,
            workspace.Name,
            share.Id,
            share.TargetType,
            share.TargetId,
            targetName,
            share.AccessLevel,
            DateTimeOffset.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        var updated = await LoadWorkspaceAsync(workspaceId, cancellationToken);
        return WorkspaceResult.Found((await ToResponsesAsync([updated!], currentUser, cancellationToken)).Single());
    }

    public async Task<WorkspaceResult> DeleteShareAsync(
        Guid workspaceId,
        Guid shareId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var workspace = await dbContext.Workspaces
            .Include(item => item.Shares)
            .SingleOrDefaultAsync(item => item.Id == workspaceId, cancellationToken);
        if (workspace is null)
        {
            return WorkspaceResult.NotFound();
        }

        if (workspace.OwnerUserId != currentUser.UserId)
        {
            return WorkspaceResult.Forbidden();
        }

        var share = workspace.Shares.SingleOrDefault(item => item.Id == shareId);
        if (share is null)
        {
            return WorkspaceResult.NotFound();
        }

        var target = await ResolveShareTargetNameAsync(share.TargetType, share.TargetId, cancellationToken);
        auditLogService.RecordWorkspaceShareRemoved(
            currentUser.UserId,
            workspace.BusinessUnitId,
            workspace.Id,
            workspace.Name,
            share.Id,
            share.TargetType,
            share.TargetId,
            target ?? "Unknown target",
            share.AccessLevel,
            DateTimeOffset.UtcNow);
        dbContext.WorkspaceShares.Remove(share);
        await dbContext.SaveChangesAsync(cancellationToken);

        var updated = await LoadWorkspaceAsync(workspaceId, cancellationToken);
        return WorkspaceResult.Found((await ToResponsesAsync([updated!], currentUser, cancellationToken)).Single());
    }

    public async Task<WorkspaceResult> AddWidgetAsync(
        Guid workspaceId,
        AddWorkspaceWidgetRequest request,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var workspace = await dbContext.Workspaces
            .Include(item => item.Shares)
            .SingleOrDefaultAsync(item => item.Id == workspaceId, cancellationToken);
        if (workspace is null)
        {
            return WorkspaceResult.NotFound();
        }

        if (!CanEdit(workspace, currentUser))
        {
            return WorkspaceResult.Forbidden();
        }

        var errors = ValidateLayout(request.X, request.Y, request.Width, request.Height)
            .Concat(ValidateConfig(request.Config))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        if (errors.Count > 0)
        {
            return WorkspaceResult.Invalid(errors);
        }

        var eligibleWidget = await widgetLibraryService.GetEligibleWidgetAsync(
            request.WidgetId,
            workspace.BusinessUnitId,
            currentUser,
            cancellationToken);
        if (eligibleWidget is null)
        {
            return WorkspaceResult.WidgetUnavailable();
        }

        var workspaceWidget = new WorkspaceWidget
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            WidgetId = eligibleWidget.Id,
            X = request.X,
            Y = request.Y,
            Width = request.Width,
            Height = request.Height,
            ConfigJson = ToConfigJson(request.Config)
        };

        dbContext.WorkspaceWidgets.Add(workspaceWidget);
        await dbContext.SaveChangesAsync(cancellationToken);

        var updated = await LoadWorkspaceAsync(workspaceId, cancellationToken);
        var widget = (await ToResponsesAsync([updated!], currentUser, cancellationToken))
            .Single()
            .Widgets
            .Single(item => item.Id == workspaceWidget.Id);

        return WorkspaceResult.WidgetUpdated(widget);
    }

    public async Task<WorkspaceResult> UpdateWidgetAsync(
        Guid workspaceId,
        Guid workspaceWidgetId,
        UpdateWorkspaceWidgetRequest request,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var workspace = await dbContext.Workspaces
            .Include(item => item.Shares)
            .Include(item => item.Widgets)
            .SingleOrDefaultAsync(item => item.Id == workspaceId, cancellationToken);
        if (workspace is null)
        {
            return WorkspaceResult.NotFound();
        }

        if (!CanEdit(workspace, currentUser))
        {
            return WorkspaceResult.Forbidden();
        }

        var workspaceWidget = workspace.Widgets.SingleOrDefault(item => item.Id == workspaceWidgetId);
        if (workspaceWidget is null)
        {
            return WorkspaceResult.NotFound();
        }

        var eligibleWidget = await widgetLibraryService.GetEligibleWidgetAsync(
            workspaceWidget.WidgetId,
            workspace.BusinessUnitId,
            currentUser,
            cancellationToken);
        if (eligibleWidget is null)
        {
            return WorkspaceResult.WidgetUnavailable();
        }

        var nextX = request.X ?? workspaceWidget.X;
        var nextY = request.Y ?? workspaceWidget.Y;
        var nextWidth = request.Width ?? workspaceWidget.Width;
        var nextHeight = request.Height ?? workspaceWidget.Height;
        var errors = ValidateLayout(nextX, nextY, nextWidth, nextHeight)
            .Concat(ValidateConfig(request.Config))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        if (errors.Count > 0)
        {
            return WorkspaceResult.Invalid(errors);
        }

        workspaceWidget.X = nextX;
        workspaceWidget.Y = nextY;
        workspaceWidget.Width = nextWidth;
        workspaceWidget.Height = nextHeight;
        if (request.Config is not null)
        {
            workspaceWidget.ConfigJson = ToConfigJson(request.Config);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var updated = await LoadWorkspaceAsync(workspaceId, cancellationToken);
        var widget = (await ToResponsesAsync([updated!], currentUser, cancellationToken))
            .Single()
            .Widgets
            .Single(item => item.Id == workspaceWidgetId);

        return WorkspaceResult.WidgetUpdated(widget);
    }

    public async Task<WorkspaceResult> DeleteWidgetAsync(
        Guid workspaceId,
        Guid workspaceWidgetId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var workspace = await dbContext.Workspaces
            .Include(item => item.Shares)
            .Include(item => item.Widgets)
            .SingleOrDefaultAsync(item => item.Id == workspaceId, cancellationToken);
        if (workspace is null)
        {
            return WorkspaceResult.NotFound();
        }

        if (!CanEdit(workspace, currentUser))
        {
            return WorkspaceResult.Forbidden();
        }

        var workspaceWidget = workspace.Widgets.SingleOrDefault(item => item.Id == workspaceWidgetId);
        if (workspaceWidget is null)
        {
            return WorkspaceResult.NotFound();
        }

        dbContext.WorkspaceWidgets.Remove(workspaceWidget);
        await dbContext.SaveChangesAsync(cancellationToken);

        return WorkspaceResult.WidgetUpdated(ToDeletedWidgetResponse(workspaceWidget));
    }

    private IQueryable<Workspace> WorkspaceQuery() =>
        dbContext.Workspaces
            .AsNoTracking()
            .Include(workspace => workspace.Shares)
            .Include(workspace => workspace.Widgets)
            .ThenInclude(workspaceWidget => workspaceWidget.Widget)
            .ThenInclude(widget => widget!.AppCatalogItem)
            .Include(workspace => workspace.Widgets)
            .ThenInclude(workspaceWidget => workspaceWidget.Widget)
            .ThenInclude(widget => widget!.Dependencies)
            .AsSplitQuery();

    private async Task<Workspace?> LoadWorkspaceAsync(
        Guid workspaceId,
        CancellationToken cancellationToken) =>
        await WorkspaceQuery()
            .SingleOrDefaultAsync(workspace => workspace.Id == workspaceId, cancellationToken);

    private async Task<IReadOnlyCollection<WorkspaceResponse>> ToResponsesAsync(
        IReadOnlyCollection<Workspace> workspaces,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var homeWorkspaceId = await dbContext.UserWorkspacePreferences
            .AsNoTracking()
            .Where(preference => preference.UserId == currentUser.UserId)
            .Select(preference => preference.HomeWorkspaceId)
            .SingleOrDefaultAsync(cancellationToken);
        var appIds = workspaces
            .SelectMany(workspace => workspace.Widgets)
            .Select(workspaceWidget => workspaceWidget.Widget?.AppCatalogItemId)
            .OfType<Guid>()
            .Distinct()
            .ToArray();
        var allowedOrigins = await dbContext.AppAllowedOrigins
            .AsNoTracking()
            .Where(origin => appIds.Contains(origin.AppCatalogItemId))
            .ToArrayAsync(cancellationToken);
        var permissions = await dbContext.AppPermissions
            .AsNoTracking()
            .Where(permission => appIds.Contains(permission.AppCatalogItemId))
            .ToArrayAsync(cancellationToken);
        var allowedOriginsByAppId = allowedOrigins
            .GroupBy(origin => origin.AppCatalogItemId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(origin => origin.Origin)
                    .OrderBy(origin => origin, StringComparer.Ordinal)
                    .ToArray() as IReadOnlyCollection<string>);
        var permissionsByAppId = permissions
            .GroupBy(permission => permission.AppCatalogItemId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(permission => permission.PermissionKey)
                    .OrderBy(permission => permission, StringComparer.Ordinal)
                    .ToArray() as IReadOnlyCollection<string>);
        var shareTargetNames = await LoadShareTargetNamesAsync(workspaces, cancellationToken);

        return workspaces
            .Select(workspace => ToResponse(
                workspace,
                currentUser,
                homeWorkspaceId,
                allowedOriginsByAppId,
                permissionsByAppId,
                shareTargetNames))
            .ToArray();
    }

    private async Task<IReadOnlyDictionary<string, string>> LoadShareTargetNamesAsync(
        IReadOnlyCollection<Workspace> workspaces,
        CancellationToken cancellationToken)
    {
        var businessUnitIds = workspaces
            .SelectMany(workspace => workspace.Shares)
            .Where(share => share.TargetType == WorkspaceShareTargetTypes.BusinessUnit)
            .Select(share => share.TargetId)
            .Distinct()
            .ToArray();
        var teamIds = workspaces
            .SelectMany(workspace => workspace.Shares)
            .Where(share => share.TargetType == WorkspaceShareTargetTypes.Team)
            .Select(share => share.TargetId)
            .Distinct()
            .ToArray();

        var targetNames = new Dictionary<string, string>(StringComparer.Ordinal);
        var businessUnits = await dbContext.BusinessUnits
            .AsNoTracking()
            .Where(unit => businessUnitIds.Contains(unit.Id))
            .Select(unit => new { unit.Id, unit.Name })
            .ToArrayAsync(cancellationToken);
        foreach (var businessUnit in businessUnits)
        {
            targetNames[ShareTargetKey(WorkspaceShareTargetTypes.BusinessUnit, businessUnit.Id)] = businessUnit.Name;
        }

        var teams = await dbContext.Teams
            .AsNoTracking()
            .Where(team => teamIds.Contains(team.Id))
            .Select(team => new { team.Id, team.Name })
            .ToArrayAsync(cancellationToken);
        foreach (var team in teams)
        {
            targetNames[ShareTargetKey(WorkspaceShareTargetTypes.Team, team.Id)] = team.Name;
        }

        return targetNames;
    }

    private static WorkspaceResponse ToResponse(
        Workspace workspace,
        CurrentUserContext currentUser,
        Guid? homeWorkspaceId,
        IReadOnlyDictionary<Guid, IReadOnlyCollection<string>> allowedOriginsByAppId,
        IReadOnlyDictionary<Guid, IReadOnlyCollection<string>> permissionsByAppId,
        IReadOnlyDictionary<string, string> shareTargetNames) =>
        new(
            workspace.Id,
            workspace.Name,
            workspace.OwnerUserId,
            workspace.BusinessUnitId,
            workspace.CreatedAt,
            workspace.UpdatedAt,
            workspace.OwnerUserId == currentUser.UserId,
            homeWorkspaceId == workspace.Id,
            workspace.OwnerUserId == currentUser.UserId || CanEdit(workspace, currentUser)
                ? WorkspaceAccessLevels.Edit
                : WorkspaceAccessLevels.View,
            workspace.Widgets
                .OrderBy(widget => widget.Y)
                .ThenBy(widget => widget.X)
                .ThenBy(widget => widget.CreatedAt)
                .Select(widget => ToWidgetResponse(widget, allowedOriginsByAppId, permissionsByAppId))
                .ToArray(),
            workspace.Shares
                .OrderBy(share => share.TargetType, StringComparer.Ordinal)
                .ThenBy(share => share.TargetId)
                .Select(share => new WorkspaceShareResponse(
                    share.Id,
                    share.TargetType,
                    share.TargetId,
                    share.AccessLevel,
                    shareTargetNames.GetValueOrDefault(
                        ShareTargetKey(share.TargetType, share.TargetId),
                        "Unknown target")))
                .ToArray());

    private static WorkspaceWidgetResponse ToWidgetResponse(
        WorkspaceWidget workspaceWidget,
        IReadOnlyDictionary<Guid, IReadOnlyCollection<string>> allowedOriginsByAppId,
        IReadOnlyDictionary<Guid, IReadOnlyCollection<string>> permissionsByAppId)
    {
        var widget = workspaceWidget.Widget!;
        var app = widget.AppCatalogItem!;
        var requiredAppKeys = app.Slug == PlatformWidgetConstants.PlatformAppKey
            ? []
            : widget.Dependencies.Count > 0
            ? widget.Dependencies
                .Select(dependency => dependency.RequiredAppKey)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(appKey => appKey, StringComparer.Ordinal)
                .ToArray()
            : [app.Slug];

        return new WorkspaceWidgetResponse(
            workspaceWidget.Id,
            widget.Id,
            widget.WidgetKey,
            widget.Name,
            widget.Description,
            app.Id,
            app.Slug,
            app.Name,
            app.Version,
            widget.RemoteEntryUrl,
            widget.ModuleScope,
            widget.ExposedModule,
            allowedOriginsByAppId.GetValueOrDefault(app.Id, []),
            requiredAppKeys,
            permissionsByAppId.GetValueOrDefault(app.Id, []),
            widget.RequiredPermission,
            widget.ConfigSchema,
            workspaceWidget.X,
            workspaceWidget.Y,
            workspaceWidget.Width,
            workspaceWidget.Height,
            ParseConfigJson(workspaceWidget.ConfigJson));
    }

    private static bool CanView(Workspace workspace, CurrentUserContext currentUser) =>
        workspace.OwnerUserId == currentUser.UserId || HasMatchingShare(workspace, currentUser, requireEdit: false);

    private static bool CanEdit(Workspace workspace, CurrentUserContext currentUser) =>
        workspace.OwnerUserId == currentUser.UserId || HasMatchingShare(workspace, currentUser, requireEdit: true);

    private static bool HasMatchingShare(
        Workspace workspace,
        CurrentUserContext currentUser,
        bool requireEdit)
    {
        var businessUnitIds = currentUser.BusinessUnits.Select(unit => unit.Id).ToHashSet();
        var teamIds = currentUser.Teams.Select(team => team.Id).ToHashSet();

        return workspace.Shares.Any(share =>
            (!requireEdit || share.AccessLevel == WorkspaceAccessLevels.Edit)
            && share.TargetType switch
            {
                WorkspaceShareTargetTypes.BusinessUnit => businessUnitIds.Contains(share.TargetId),
                WorkspaceShareTargetTypes.Team => teamIds.Contains(share.TargetId),
                _ => false
            });
    }

    private static Dictionary<string, string[]> ValidateWorkspaceRequest(
        CreateWorkspaceRequest request,
        CurrentUserContext currentUser)
    {
        var errors = ValidateWorkspaceName(request.Name);
        var currentBusinessUnitIds = currentUser.BusinessUnits.Select(unit => unit.Id).ToHashSet();
        if (currentBusinessUnitIds.Count == 0)
        {
            errors["businessUnitId"] = ["Current user must belong to a business unit."];
        }
        else if (request.BusinessUnitId is not null && !currentBusinessUnitIds.Contains(request.BusinessUnitId.Value))
        {
            errors["businessUnitId"] = ["Workspace business unit must belong to the current user."];
        }

        return errors;
    }

    private async Task<(bool IsValid, string Field, string Message, string TargetName)> ValidateShareTargetAsync(
        Guid workspaceBusinessUnitId,
        string targetType,
        Guid targetId,
        CancellationToken cancellationToken)
    {
        if (targetType == WorkspaceShareTargetTypes.BusinessUnit)
        {
            var businessUnit = await dbContext.BusinessUnits
                .AsNoTracking()
                .SingleOrDefaultAsync(unit => unit.Id == targetId, cancellationToken);
            if (businessUnit is null)
            {
                return (false, "targetId", "Share target business unit was not found.", string.Empty);
            }

            if (businessUnit.Id != workspaceBusinessUnitId)
            {
                return (false, "targetId", "Workspace sharing cannot cross business units.", string.Empty);
            }

            return (true, string.Empty, string.Empty, businessUnit.Name);
        }

        var team = await dbContext.Teams
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == targetId, cancellationToken);
        if (team is null)
        {
            return (false, "targetId", "Share target team was not found.", string.Empty);
        }

        if (team.BusinessUnitId != workspaceBusinessUnitId)
        {
            return (false, "targetId", "Workspace sharing cannot cross business units.", string.Empty);
        }

        return (true, string.Empty, string.Empty, team.Name);
    }

    private async Task<string?> ResolveShareTargetNameAsync(
        string targetType,
        Guid targetId,
        CancellationToken cancellationToken)
    {
        if (targetType == WorkspaceShareTargetTypes.BusinessUnit)
        {
            return await dbContext.BusinessUnits
                .AsNoTracking()
                .Where(unit => unit.Id == targetId)
                .Select(unit => unit.Name)
                .SingleOrDefaultAsync(cancellationToken);
        }

        if (targetType == WorkspaceShareTargetTypes.Team)
        {
            return await dbContext.Teams
                .AsNoTracking()
                .Where(team => team.Id == targetId)
                .Select(team => team.Name)
                .SingleOrDefaultAsync(cancellationToken);
        }

        return null;
    }

    private static Dictionary<string, string[]> ValidateShareRequest(ShareWorkspaceRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.TargetType))
        {
            errors["targetType"] = ["Share target type is required."];
        }
        else if (request.TargetType.Trim() is not WorkspaceShareTargetTypes.BusinessUnit and not WorkspaceShareTargetTypes.Team)
        {
            errors["targetType"] = ["Share target type must be BusinessUnit or Team."];
        }

        if (request.TargetId == Guid.Empty)
        {
            errors["targetId"] = ["Share target ID is required."];
        }

        if (string.IsNullOrWhiteSpace(request.AccessLevel))
        {
            errors["accessLevel"] = ["Access level is required."];
        }
        else if (request.AccessLevel.Trim() is not WorkspaceAccessLevels.View and not WorkspaceAccessLevels.Edit)
        {
            errors["accessLevel"] = ["Access level must be view or edit."];
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidateWorkspaceName(string? name)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(name))
        {
            errors["name"] = ["Workspace name is required."];
        }
        else if (name.Trim().Length > 200)
        {
            errors["name"] = ["Workspace name must be 200 characters or fewer."];
        }

        return errors;
    }

    private static string ShareTargetKey(string targetType, Guid targetId) =>
        $"{targetType}:{targetId}";

    private static Dictionary<string, string[]> ValidateLayout(
        int x,
        int y,
        int width,
        int height)
    {
        var errors = new Dictionary<string, string[]>();
        if (x < 0)
        {
            errors["x"] = ["Widget x position must be zero or greater."];
        }

        if (y < 0)
        {
            errors["y"] = ["Widget y position must be zero or greater."];
        }

        if (width <= 0 || width > MaximumGridWidth)
        {
            errors["width"] = [$"Widget width must be between 1 and {MaximumGridWidth}."];
        }

        if (height <= 0 || height > MaximumGridHeight)
        {
            errors["height"] = [$"Widget height must be between 1 and {MaximumGridHeight}."];
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidateConfig(JsonElement? config)
    {
        if (config is null)
        {
            return [];
        }

        return config.Value.ValueKind is JsonValueKind.Object
            ? []
            : new Dictionary<string, string[]>
            {
                ["config"] = ["Widget config must be a JSON object."]
            };
    }

    private static string ToConfigJson(JsonElement? config) =>
        config is null ? "{}" : config.Value.GetRawText();

    private static JsonElement ParseConfigJson(string configJson)
    {
        using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(configJson) ? "{}" : configJson);
        return document.RootElement.Clone();
    }

    private static WorkspaceResponse ToDeletedResponse(Workspace workspace) =>
        new(
            workspace.Id,
            workspace.Name,
            workspace.OwnerUserId,
            workspace.BusinessUnitId,
            workspace.CreatedAt,
            workspace.UpdatedAt,
            true,
            false,
            WorkspaceAccessLevels.Edit,
            [],
            []);

    private static WorkspaceWidgetResponse ToDeletedWidgetResponse(WorkspaceWidget workspaceWidget)
    {
        using var document = JsonDocument.Parse("{}");

        return new WorkspaceWidgetResponse(
            workspaceWidget.Id,
            workspaceWidget.WidgetId,
            string.Empty,
            string.Empty,
            string.Empty,
            Guid.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            [],
            [],
            [],
            string.Empty,
            "{}",
            workspaceWidget.X,
            workspaceWidget.Y,
            workspaceWidget.Width,
            workspaceWidget.Height,
            document.RootElement.Clone());
    }
}
