using Platform.Api.Authorization;

namespace Platform.Api.Widgets;

public static class PlatformWidgetConstants
{
    public static readonly Guid PlatformAppId = Guid.Parse("07000000-0000-0000-0000-000000000000");
    public static readonly Guid PlatformInsightsWidgetId = Guid.Parse("09000000-0000-0000-0000-000000000000");
    public static readonly Guid PlatformNotificationsWidgetId = Guid.Parse("09000000-0000-0000-0000-000000000010");
    public static readonly Guid PlatformRecentActivityWidgetId = Guid.Parse("09000000-0000-0000-0000-000000000020");
    public static readonly Guid PlatformWorkspaceShortcutsWidgetId = Guid.Parse("09000000-0000-0000-0000-000000000030");

    public const string PlatformAppKey = "platform";
    public const string PlatformInsightsWidgetKey = "platform-insights";
    public const string PlatformNotificationsWidgetKey = "platform-notifications";
    public const string PlatformRecentActivityWidgetKey = "platform-recent-activity";
    public const string PlatformWorkspaceShortcutsWidgetKey = "platform-workspace-shortcuts";
    public const string PlatformInsightsModuleScope = "platform";
    public const string PlatformNotificationsExposedModule = "./widgets/PlatformNotifications";
    public const string PlatformRecentActivityExposedModule = "./widgets/PlatformRecentActivity";
    public const string PlatformWorkspaceShortcutsExposedModule = "./widgets/PlatformWorkspaceShortcuts";
    public const string PlatformInsightsExposedModule = "./widgets/PlatformInsights";
    public const string PlatformInsightsRemoteEntryUrl = "platform://local/widgets";
    public const string PlatformAccessPermission = PlatformPermissions.AccessPlatform;
}
