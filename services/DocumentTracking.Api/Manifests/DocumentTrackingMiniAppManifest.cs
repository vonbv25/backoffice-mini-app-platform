namespace DocumentTracking.Api.Manifests;

public static class DocumentTrackingMiniAppManifest
{
    public static MiniAppManifestResponse Create(IConfiguration? configuration = null)
    {
        var metadata = MiniAppManifestMetadata.FromConfiguration(
            configuration,
            "AppRegistry:DocumentTracking",
            new MiniAppManifestMetadata(
                RemoteEntryUrl: "http://127.0.0.1:5175/remoteEntry.js",
                ModuleScope: "documentTracking",
                ExposedModule: "./DocumentTrackingApp",
                AllowedOrigins: ["http://127.0.0.1:5175", "http://localhost:5175"]));

        return
        new(
            AppKey: "document-tracking",
            Name: "Document Tracking",
            Version: "1.0.0",
            Description: "Track backoffice documents from receipt through review and archive.",
            RemoteEntryUrl: metadata.RemoteEntryUrl,
            ModuleScope: metadata.ModuleScope,
            ExposedModule: metadata.ExposedModule,
            AllowedOrigins: metadata.AllowedOrigins,
            Permissions:
            [
                "document_tracking.view",
                "document_tracking.create_document",
                "document_tracking.update_document"
            ],
            Widgets:
            [
                new MiniAppManifestWidgetResponse(
                    WidgetKey: "document-status-summary",
                    Name: "Document status summary",
                    Description: "Counts documents by workflow status.",
                    RemoteEntryUrl: metadata.RemoteEntryUrl,
                    ModuleScope: metadata.ModuleScope,
                    ExposedModule: "./widgets/DocumentStatusSummary",
                    DefaultWidth: 4,
                    DefaultHeight: 3,
                    RequiredPermission: "document_tracking.view",
                    ConfigSchema: "{}",
                    RequiredAppKeys: ["document-tracking"]),
                new MiniAppManifestWidgetResponse(
                    WidgetKey: "document-aging",
                    Name: "Document aging",
                    Description: "Open documents grouped by age since receipt.",
                    RemoteEntryUrl: metadata.RemoteEntryUrl,
                    ModuleScope: metadata.ModuleScope,
                    ExposedModule: "./widgets/DocumentAging",
                    DefaultWidth: 4,
                    DefaultHeight: 3,
                    RequiredPermission: "document_tracking.view",
                    ConfigSchema: "{}",
                    RequiredAppKeys: ["document-tracking"])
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
