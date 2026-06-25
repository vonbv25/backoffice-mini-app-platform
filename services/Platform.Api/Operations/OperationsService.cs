using Microsoft.EntityFrameworkCore;
using Platform.Api.Authentication;
using Platform.Api.Authorization;
using Platform.Api.Data;
using Platform.Api.Entities;

namespace Platform.Api.Operations;

public sealed class OperationsService(PlatformDbContext dbContext)
{
    public async Task<OperationsOverviewResponse?> GetOverviewAsync(
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var businessUnit = currentUser.BusinessUnits.FirstOrDefault();
        if (businessUnit is null)
        {
            return null;
        }

        var businessUnitId = businessUnit.Id;
        var teamIds = currentUser.Teams
            .Where(team => team.BusinessUnitId == businessUnitId)
            .Select(team => team.Id)
            .ToArray();

        var openTasksQuery = dbContext.WorkflowTasks
            .AsNoTracking()
            .Include(task => task.WorkflowInstance)
            .ThenInclude(instance => instance!.WorkflowDefinition)
            .Where(task =>
                task.WorkflowInstance != null
                && task.WorkflowInstance.BusinessUnitId == businessUnitId
                && task.Status != "completed"
                && task.Status != "cancelled");

        var myOpenTasksQuery = openTasksQuery
            .Where(task =>
                task.AssignedToUserId == currentUser.UserId
                || (task.AssignedToTeamId != null && teamIds.Contains(task.AssignedToTeamId.Value)));
        var myOpenTasks = dbContext.Database.IsSqlite()
            ? (await myOpenTasksQuery.ToArrayAsync(cancellationToken))
                .OrderBy(task => task.DueAt ?? DateTimeOffset.MaxValue)
                .ThenBy(task => task.Title, StringComparer.Ordinal)
                .Take(6)
                .ToArray()
            : await myOpenTasksQuery
                .OrderBy(task => task.DueAt ?? DateTimeOffset.MaxValue)
                .ThenBy(task => task.Title)
                .Take(6)
                .ToArrayAsync(cancellationToken);

        var pendingApprovalCount = await openTasksQuery
            .CountAsync(task => task.RequiredRole == "checker" || task.Title.ToLower().Contains("approve"), cancellationToken);
        var dueSoonCutoff = DateTimeOffset.UtcNow.AddDays(3);
        var documentSlaRiskCount = dbContext.Database.IsSqlite()
            ? (await openTasksQuery
                .Where(task =>
                    task.WorkflowInstance != null
                    && task.WorkflowInstance.SubjectType == "document")
                .ToArrayAsync(cancellationToken))
                .Count(task => task.DueAt is not null && task.DueAt <= dueSoonCutoff)
            : await openTasksQuery
                .CountAsync(task =>
                    task.WorkflowInstance != null
                    && task.WorkflowInstance.SubjectType == "document"
                    && task.DueAt != null
                    && task.DueAt <= dueSoonCutoff,
                    cancellationToken);
        var evidenceCount = await dbContext.EvidenceItems
            .AsNoTracking()
            .CountAsync(evidence => evidence.BusinessUnitId == businessUnitId, cancellationToken);
        var auditLogCount = await dbContext.AuditLogs
            .AsNoTracking()
            .CountAsync(log => log.BusinessUnitId == businessUnitId, cancellationToken);
        var activeWorkflowCount = await dbContext.WorkflowInstances
            .AsNoTracking()
            .CountAsync(instance => instance.BusinessUnitId == businessUnitId && instance.Status == "active", cancellationToken);

        var moduleHealth = await ListModuleHealthAsync(businessUnitId, cancellationToken);
        var organizationUnits = await dbContext.OrganizationUnits
            .AsNoTracking()
            .Where(unit => unit.BusinessUnitId == businessUnitId)
            .OrderBy(unit => unit.Type)
            .ThenBy(unit => unit.Name)
            .Select(unit => new OrganizationUnitResponse(
                unit.Id,
                unit.Code,
                unit.Name,
                unit.Type,
                unit.ParentOrganizationUnitId))
            .ToArrayAsync(cancellationToken);

        return new OperationsOverviewResponse(
            businessUnitId,
            businessUnit.Name,
            [
                new OperationsMetricResponse("pending-approvals", "Pending approvals", pendingApprovalCount, "warning"),
                new OperationsMetricResponse("document-sla-risk", "Document SLA risk", documentSlaRiskCount, "critical"),
                new OperationsMetricResponse("active-workflows", "Active workflows", activeWorkflowCount, "info"),
                new OperationsMetricResponse("audit-evidence", "Audit evidence", evidenceCount + auditLogCount, "success")
            ],
            myOpenTasks.Select(ToTaskResponse).ToArray(),
            moduleHealth,
            organizationUnits,
            DateTimeOffset.UtcNow);
    }

    public async Task<OperationsResult<IReadOnlyCollection<WorkflowDefinitionSummaryResponse>>> ListWorkflowDefinitionsAsync(
        Guid businessUnitId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.BusinessUnits.AsNoTracking().AnyAsync(unit => unit.Id == businessUnitId, cancellationToken))
        {
            return OperationsResult<IReadOnlyCollection<WorkflowDefinitionSummaryResponse>>.NotFound();
        }

        if (!CanManageBusinessUnit(currentUser, businessUnitId))
        {
            return OperationsResult<IReadOnlyCollection<WorkflowDefinitionSummaryResponse>>.Forbidden();
        }

        var activeInstancesByDefinition = await dbContext.WorkflowInstances
            .AsNoTracking()
            .Where(instance => instance.BusinessUnitId == businessUnitId && instance.Status == "active")
            .GroupBy(instance => instance.WorkflowDefinitionId)
            .Select(group => new { DefinitionId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.DefinitionId, item => item.Count, cancellationToken);

        var openTasksByDefinition = await dbContext.WorkflowTasks
            .AsNoTracking()
            .Include(task => task.WorkflowInstance)
            .Where(task =>
                task.WorkflowInstance != null
                && task.WorkflowInstance.BusinessUnitId == businessUnitId
                && task.Status != "completed"
                && task.Status != "cancelled")
            .GroupBy(task => task.WorkflowInstance!.WorkflowDefinitionId)
            .Select(group => new { DefinitionId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.DefinitionId, item => item.Count, cancellationToken);

        var workflows = await dbContext.WorkflowDefinitions
            .AsNoTracking()
            .Where(definition => definition.BusinessUnitId == businessUnitId)
            .OrderBy(definition => definition.Name)
            .Select(definition => new WorkflowDefinitionSummaryResponse(
                definition.Id,
                definition.BusinessUnitId,
                definition.WorkflowKey,
                definition.Name,
                definition.Description,
                definition.ModuleKey,
                definition.IsEnabled,
                activeInstancesByDefinition.GetValueOrDefault(definition.Id),
                openTasksByDefinition.GetValueOrDefault(definition.Id),
                definition.UpdatedAt))
            .ToArrayAsync(cancellationToken);

        return OperationsResult<IReadOnlyCollection<WorkflowDefinitionSummaryResponse>>.Success(workflows);
    }

    private async Task<IReadOnlyCollection<OperationsModuleHealthResponse>> ListModuleHealthAsync(
        Guid businessUnitId,
        CancellationToken cancellationToken)
    {
        var modules = await dbContext.AppInstallations
            .AsNoTracking()
            .Include(installation => installation.AppCatalogItem)
            .Where(installation => installation.BusinessUnitId == businessUnitId)
            .OrderBy(installation => installation.AppName)
            .ToArrayAsync(cancellationToken);
        var openTasks = await dbContext.WorkflowTasks
            .AsNoTracking()
            .Include(task => task.WorkflowInstance)
            .ThenInclude(instance => instance!.WorkflowDefinition)
            .Where(task =>
                task.WorkflowInstance != null
                && task.WorkflowInstance.BusinessUnitId == businessUnitId
                && task.Status != "completed"
                && task.Status != "cancelled"
                && task.WorkflowInstance.WorkflowDefinition != null)
            .GroupBy(task => task.WorkflowInstance!.WorkflowDefinition!.ModuleKey ?? "platform")
            .Select(group => new { ModuleKey = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.ModuleKey, item => item.Count, cancellationToken);

        return modules.Select(module => new OperationsModuleHealthResponse(
            module.AppKey,
            module.AppName,
            module.AppCatalogItem?.Category ?? "Operations",
            module.Status == "Installed" ? "Healthy" : module.Status,
            openTasks.GetValueOrDefault(module.AppKey)))
            .ToArray();
    }

    private static OperationsTaskResponse ToTaskResponse(WorkflowTask task) =>
        new(
            task.Id,
            task.Title,
            task.Status,
            task.WorkflowInstance?.WorkflowDefinition?.Name ?? "Workflow",
            task.WorkflowInstance?.SubjectType ?? "record",
            task.WorkflowInstance?.SubjectId ?? string.Empty,
            task.DueAt);

    private static bool CanManageBusinessUnit(CurrentUserContext currentUser, Guid businessUnitId) =>
        currentUser.IsInRole(PlatformRoles.Admin)
        || (currentUser.Permissions.Contains(PlatformPermissions.ManageTenant, StringComparer.Ordinal)
            && currentUser.TenantAdminBusinessUnitIds.Contains(businessUnitId));
}

public sealed record OperationsResult<T>(
    OperationsResultStatus Status,
    T? Value = default)
{
    public static OperationsResult<T> Success(T value) => new(OperationsResultStatus.Success, value);

    public static OperationsResult<T> Forbidden() => new(OperationsResultStatus.Forbidden);

    public static OperationsResult<T> NotFound() => new(OperationsResultStatus.NotFound);
}

public enum OperationsResultStatus
{
    Success,
    Forbidden,
    NotFound
}
