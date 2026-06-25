namespace Platform.Api.Workspaces;

public sealed record WorkspaceResult(
    WorkspaceResultStatus Status,
    WorkspaceResponse? Workspace = null,
    IReadOnlyCollection<WorkspaceResponse>? Workspaces = null,
    WorkspaceWidgetResponse? Widget = null,
    Dictionary<string, string[]>? Errors = null)
{
    public static WorkspaceResult Listed(IReadOnlyCollection<WorkspaceResponse> workspaces) =>
        new(WorkspaceResultStatus.Success, Workspaces: workspaces);

    public static WorkspaceResult Found(WorkspaceResponse workspace) =>
        new(WorkspaceResultStatus.Success, Workspace: workspace);

    public static WorkspaceResult WidgetUpdated(WorkspaceWidgetResponse widget) =>
        new(WorkspaceResultStatus.Success, Widget: widget);

    public static WorkspaceResult NotFound() =>
        new(WorkspaceResultStatus.NotFound);

    public static WorkspaceResult Forbidden() =>
        new(WorkspaceResultStatus.Forbidden);

    public static WorkspaceResult WidgetUnavailable() =>
        new(WorkspaceResultStatus.WidgetUnavailable);

    public static WorkspaceResult Invalid(Dictionary<string, string[]> errors) =>
        new(WorkspaceResultStatus.Invalid, Errors: errors);
}

public enum WorkspaceResultStatus
{
    Success,
    NotFound,
    Forbidden,
    WidgetUnavailable,
    Invalid
}
