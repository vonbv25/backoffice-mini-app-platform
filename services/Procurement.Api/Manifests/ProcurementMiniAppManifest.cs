namespace Procurement.Api.Manifests;

public static class ProcurementMiniAppManifest
{
    public static MiniAppManifestResponse Create(IConfiguration? configuration = null)
    {
        var metadata = MiniAppManifestMetadata.FromConfiguration(
            configuration,
            "AppRegistry:Procurement",
            new MiniAppManifestMetadata(
                RemoteEntryUrl: "http://127.0.0.1:5174/remoteEntry.js",
                ModuleScope: "procurement",
                ExposedModule: "./App",
                AllowedOrigins: ["http://127.0.0.1:5174", "http://localhost:5174"]));

        return
        new(
            AppKey: "procurement",
            Name: "Procurement",
            Version: "1.0.0",
            Description: "Manage purchase requests, approvals, and procurement work queues.",
            RemoteEntryUrl: metadata.RemoteEntryUrl,
            ModuleScope: metadata.ModuleScope,
            ExposedModule: metadata.ExposedModule,
            AllowedOrigins: metadata.AllowedOrigins,
            Permissions:
            [
                "procurement.view",
                "procurement.create_request",
                "procurement.approve_request"
            ],
            Widgets:
            [
                new MiniAppManifestWidgetResponse(
                    WidgetKey: "pending-approvals",
                    Name: "Pending approvals",
                    Description: "Purchase requests waiting for approval.",
                    RemoteEntryUrl: metadata.RemoteEntryUrl,
                    ModuleScope: metadata.ModuleScope,
                    ExposedModule: "./widgets/PendingApprovals",
                    DefaultWidth: 4,
                    DefaultHeight: 3,
                    RequiredPermission: "procurement.approve_request",
                    ConfigSchema: "{}",
                    RequiredAppKeys: ["procurement"]),
                new MiniAppManifestWidgetResponse(
                    WidgetKey: "my-purchase-requests",
                    Name: "My purchase requests",
                    Description: "Purchase requests created by the current user.",
                    RemoteEntryUrl: metadata.RemoteEntryUrl,
                    ModuleScope: metadata.ModuleScope,
                    ExposedModule: "./widgets/MyPurchaseRequests",
                    DefaultWidth: 4,
                    DefaultHeight: 3,
                    RequiredPermission: "procurement.view",
                    ConfigSchema: "{}",
                    RequiredAppKeys: ["procurement"]),
                new MiniAppManifestWidgetResponse(
                    WidgetKey: "procurement-request-status",
                    Name: "Procurement request status",
                    Description: "Counts purchase requests by workflow status.",
                    RemoteEntryUrl: metadata.RemoteEntryUrl,
                    ModuleScope: metadata.ModuleScope,
                    ExposedModule: "./widgets/RequestStatus",
                    DefaultWidth: 4,
                    DefaultHeight: 3,
                    RequiredPermission: "procurement.view",
                    ConfigSchema: "{}",
                    RequiredAppKeys: ["procurement"]),
                new MiniAppManifestWidgetResponse(
                    WidgetKey: "procurement-spend-trend",
                    Name: "Procurement spend trend",
                    Description: "Recent monthly purchase request value trend.",
                    RemoteEntryUrl: metadata.RemoteEntryUrl,
                    ModuleScope: metadata.ModuleScope,
                    ExposedModule: "./widgets/SpendTrend",
                    DefaultWidth: 4,
                    DefaultHeight: 3,
                    RequiredPermission: "procurement.view",
                    ConfigSchema: "{}",
                    RequiredAppKeys: ["procurement"])
            ]);
    }
}

internal sealed record MiniAppManifestMetadata(
    string RemoteEntryUrl,
    string ModuleScope,
    string ExposedModule,
    IReadOnlyCollection<string> AllowedOrigins)
{
    public static MiniAppManifestMetadata FromConfiguration(
        IConfiguration? configuration,
        string sectionName,
        MiniAppManifestMetadata defaults)
    {
        if (configuration is null)
        {
            return defaults;
        }

        var remoteEntryUrl = GetString(configuration, $"{sectionName}:RemoteEntryUrl", defaults.RemoteEntryUrl);
        var allowedOrigins = configuration.GetSection($"{sectionName}:AllowedOrigins").Get<string[]>();
        return new MiniAppManifestMetadata(
            RemoteEntryUrl: remoteEntryUrl,
            ModuleScope: GetString(configuration, $"{sectionName}:ModuleScope", defaults.ModuleScope),
            ExposedModule: GetString(configuration, $"{sectionName}:ExposedModule", defaults.ExposedModule),
            AllowedOrigins: allowedOrigins is { Length: > 0 }
                ? allowedOrigins
                : InferAllowedOrigins(remoteEntryUrl, defaults.AllowedOrigins));
    }

    private static string GetString(IConfiguration configuration, string key, string defaultValue) =>
        string.IsNullOrWhiteSpace(configuration[key])
            ? defaultValue
            : configuration[key]!;

    private static IReadOnlyCollection<string> InferAllowedOrigins(
        string remoteEntryUrl,
        IReadOnlyCollection<string> defaults)
    {
        if (!Uri.TryCreate(remoteEntryUrl, UriKind.Absolute, out var uri))
        {
            return defaults;
        }

        return [uri.GetLeftPart(UriPartial.Authority)];
    }
}

public sealed record MiniAppManifestResponse(
    string AppKey,
    string Name,
    string Version,
    string Description,
    string RemoteEntryUrl,
    string ModuleScope,
    string ExposedModule,
    IReadOnlyCollection<string> AllowedOrigins,
    IReadOnlyCollection<string> Permissions,
    IReadOnlyCollection<MiniAppManifestWidgetResponse> Widgets);

public sealed record MiniAppManifestWidgetResponse(
    string WidgetKey,
    string Name,
    string Description,
    string RemoteEntryUrl,
    string ModuleScope,
    string ExposedModule,
    int DefaultWidth,
    int DefaultHeight,
    string RequiredPermission,
    string ConfigSchema,
    IReadOnlyCollection<string> RequiredAppKeys);
