namespace Platform.Api.Operations;

public sealed record OperationsOverviewResponse(
    Guid BusinessUnitId,
    string BusinessUnitName,
    IReadOnlyCollection<OperationsMetricResponse> Metrics,
    IReadOnlyCollection<OperationsTaskResponse> Tasks,
    IReadOnlyCollection<OperationsModuleHealthResponse> ModuleHealth,
    IReadOnlyCollection<OrganizationUnitResponse> OrganizationUnits,
    DateTimeOffset GeneratedAt);

public sealed record OperationsMetricResponse(
    string Key,
    string Label,
    int Value,
    string Tone);

public sealed record OperationsTaskResponse(
    Guid Id,
    string Title,
    string Status,
    string WorkflowName,
    string SubjectType,
    string SubjectId,
    DateTimeOffset? DueAt);

public sealed record OperationsModuleHealthResponse(
    string ModuleKey,
    string Name,
    string Category,
    string Status,
    int OpenWorkItems);

public sealed record OrganizationUnitResponse(
    Guid Id,
    string Code,
    string Name,
    string Type,
    Guid? ParentOrganizationUnitId);

public sealed record WorkflowDefinitionSummaryResponse(
    Guid Id,
    Guid BusinessUnitId,
    string WorkflowKey,
    string Name,
    string Description,
    string? ModuleKey,
    bool IsEnabled,
    int ActiveInstances,
    int OpenTasks,
    DateTimeOffset UpdatedAt);
