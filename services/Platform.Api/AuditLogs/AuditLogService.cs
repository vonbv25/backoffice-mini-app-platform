using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Platform.Api.Data;
using Platform.Api.Entities;

namespace Platform.Api.AuditLogs;

public sealed class AuditLogService(PlatformDbContext dbContext)
{
    public const string AppInstalledEventType = "APP_INSTALLED";
    public const string AppWidgetsRegisteredEventType = "APP_WIDGETS_REGISTERED";
    public const string TokenIssuedEventType = "TOKEN_ISSUED";
    public const string WorkspaceSharedEventType = "WORKSPACE_SHARED";
    public const string WorkspaceShareRemovedEventType = "WORKSPACE_SHARE_REMOVED";
    public const string WorkspaceDeletedEventType = "WORKSPACE_DELETED";

    public void RecordAppInstalled(
        Guid actorUserId,
        Guid businessUnitId,
        Guid appCatalogItemId,
        Guid appInstallationId,
        string appKey,
        IReadOnlyCollection<string> permissionKeys,
        DateTimeOffset occurredAt)
    {
        dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AppInstalledEventType,
            ActorUserId = actorUserId,
            BusinessUnitId = businessUnitId,
            AppCatalogItemId = appCatalogItemId,
            AppInstallationId = appInstallationId,
            DetailsJson = JsonSerializer.Serialize(new
            {
                appId = appCatalogItemId,
                appKey,
                businessUnitId,
                installedByUserId = actorUserId,
                permissions = permissionKeys
            }),
            OccurredAt = occurredAt
        });
    }

    public void RecordAppWidgetsRegistered(
        Guid actorUserId,
        Guid businessUnitId,
        Guid appCatalogItemId,
        Guid appInstallationId,
        string appKey,
        IReadOnlyCollection<RegisteredWidgetAuditItem> widgets,
        DateTimeOffset occurredAt)
    {
        dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AppWidgetsRegisteredEventType,
            ActorUserId = actorUserId,
            BusinessUnitId = businessUnitId,
            AppCatalogItemId = appCatalogItemId,
            AppInstallationId = appInstallationId,
            DetailsJson = JsonSerializer.Serialize(new
            {
                appId = appCatalogItemId,
                appKey,
                businessUnitId,
                widgets = widgets.Select(widget => new
                {
                    widget.widgetKey,
                    widget.requiredAppKeys
                })
            }),
            OccurredAt = occurredAt
        });
    }

    public void RecordAppTokenIssued(
        Guid actorUserId,
        Guid businessUnitId,
        Guid appCatalogItemId,
        Guid appInstallationId,
        string appKey,
        string tokenId,
        string audience,
        DateTimeOffset expiresAt,
        IReadOnlyCollection<string> permissionKeys,
        DateTimeOffset occurredAt)
    {
        dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = TokenIssuedEventType,
            ActorUserId = actorUserId,
            BusinessUnitId = businessUnitId,
            AppCatalogItemId = appCatalogItemId,
            AppInstallationId = appInstallationId,
            DetailsJson = JsonSerializer.Serialize(new
            {
                appId = appCatalogItemId,
                appKey,
                businessUnitId,
                issuedToUserId = actorUserId,
                tokenId,
                audience,
                expiresAt,
                permissions = permissionKeys
            }),
            OccurredAt = occurredAt
        });
    }

    public void RecordWorkspaceShared(
        Guid actorUserId,
        Guid businessUnitId,
        Guid workspaceId,
        string workspaceName,
        Guid shareId,
        string targetType,
        Guid targetId,
        string targetName,
        string accessLevel,
        DateTimeOffset occurredAt)
    {
        dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = WorkspaceSharedEventType,
            ActorUserId = actorUserId,
            BusinessUnitId = businessUnitId,
            DetailsJson = JsonSerializer.Serialize(new
            {
                workspaceId,
                workspaceName,
                shareId,
                targetType,
                targetId,
                targetName,
                accessLevel
            }),
            OccurredAt = occurredAt
        });
    }

    public void RecordWorkspaceShareRemoved(
        Guid actorUserId,
        Guid businessUnitId,
        Guid workspaceId,
        string workspaceName,
        Guid shareId,
        string targetType,
        Guid targetId,
        string targetName,
        string accessLevel,
        DateTimeOffset occurredAt)
    {
        dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = WorkspaceShareRemovedEventType,
            ActorUserId = actorUserId,
            BusinessUnitId = businessUnitId,
            DetailsJson = JsonSerializer.Serialize(new
            {
                workspaceId,
                workspaceName,
                shareId,
                targetType,
                targetId,
                targetName,
                accessLevel
            }),
            OccurredAt = occurredAt
        });
    }

    public void RecordWorkspaceDeleted(
        Guid actorUserId,
        Guid businessUnitId,
        Guid workspaceId,
        string workspaceName,
        DateTimeOffset occurredAt)
    {
        dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = WorkspaceDeletedEventType,
            ActorUserId = actorUserId,
            BusinessUnitId = businessUnitId,
            DetailsJson = JsonSerializer.Serialize(new
            {
                workspaceId,
                workspaceName
            }),
            OccurredAt = occurredAt
        });
    }

    public async Task<IReadOnlyCollection<AuditLogResponse>> ListRecentAsync(
        int limit,
        CancellationToken cancellationToken)
    {
        var safeLimit = Math.Clamp(limit, 1, 500);

        var query = dbContext.AuditLogs
            .AsNoTracking()
            .Include(auditLog => auditLog.ActorUser)
            .Include(auditLog => auditLog.BusinessUnit)
            .Include(auditLog => auditLog.AppCatalogItem);
        var auditLogs = dbContext.Database.IsSqlite()
            ? (await query.ToArrayAsync(cancellationToken))
                .OrderByDescending(auditLog => auditLog.OccurredAt)
                .ThenByDescending(auditLog => auditLog.CreatedAt)
                .Take(safeLimit)
                .ToArray()
            : await query
                .OrderByDescending(auditLog => auditLog.OccurredAt)
                .ThenByDescending(auditLog => auditLog.CreatedAt)
                .Take(safeLimit)
                .ToArrayAsync(cancellationToken);

        return auditLogs
            .Select(ToResponse)
            .ToArray();
    }

    private static AuditLogResponse ToResponse(AuditLog auditLog) =>
        new(
            Id: auditLog.Id,
            EventType: auditLog.EventType,
            ActorUserId: auditLog.ActorUserId,
            ActorEmail: auditLog.ActorUser?.Email,
            ActorDisplayName: auditLog.ActorUser?.DisplayName,
            BusinessUnitId: auditLog.BusinessUnitId,
            BusinessUnitName: auditLog.BusinessUnit?.Name,
            AppCatalogItemId: auditLog.AppCatalogItemId,
            AppKey: auditLog.AppCatalogItem?.Slug,
            AppName: auditLog.AppCatalogItem?.Name,
            AppInstallationId: auditLog.AppInstallationId,
            Details: ParseDetails(auditLog.DetailsJson),
            OccurredAt: auditLog.OccurredAt);

    private static JsonElement ParseDetails(string detailsJson)
    {
        using var document = JsonDocument.Parse(detailsJson);
        return document.RootElement.Clone();
    }
}

public sealed record RegisteredWidgetAuditItem(
    string widgetKey,
    IReadOnlyCollection<string> requiredAppKeys);
