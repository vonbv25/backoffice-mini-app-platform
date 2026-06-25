namespace Platform.Api.Widgets;

public sealed record PlatformInsightsResponse(
    int MyAppsCount,
    int WorkspaceCount,
    int SharedWorkspaceCount,
    int AvailableWidgetCount,
    int CurrentWorkspaceWidgetCount,
    DateTimeOffset GeneratedAt);
