using Platform.Api.AppManifests;

namespace Platform.Api.Tests.AppManifests;

public sealed class AppManifestValidatorTests
{
    private readonly AppManifestValidator _validator = new();

    [Fact]
    public void Validate_accepts_valid_manifest()
    {
        var result = _validator.Validate(ValidManifest());

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_accepts_procurement_manifest_permission_keys()
    {
        var manifest = ValidManifest() with
        {
            Version = "1.0.0",
            Permissions =
            [
                "procurement.view",
                "procurement.create_request",
                "procurement.approve_request"
            ],
            Widgets =
            [
                Widget(
                    WidgetKey: "pending-approvals",
                    Name: "Pending approvals",
                    Description: "Purchase requests waiting for approval.",
                    ExposedModule: "./widgets/PendingApprovals"),
                Widget(
                    WidgetKey: "my-purchase-requests",
                    Name: "My purchase requests",
                    Description: "Purchase requests created by the current user.",
                    ExposedModule: "./widgets/MyPurchaseRequests")
            ]
        };

        var result = _validator.Validate(manifest);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_rejects_missing_required_fields()
    {
        var manifest = new AppManifestDto(
            AppKey: " ",
            Name: null,
            Version: "",
            Description: " ",
            RemoteEntryUrl: null,
            ModuleScope: null,
            ExposedModule: null,
            AllowedOrigins: [],
            Permissions: null,
            Widgets: []);

        var result = _validator.Validate(manifest);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Field == "appKey");
        Assert.Contains(result.Errors, error => error.Field == "name");
        Assert.Contains(result.Errors, error => error.Field == "version");
        Assert.Contains(result.Errors, error => error.Field == "description");
        Assert.Contains(result.Errors, error => error.Field == "remoteEntryUrl");
        Assert.Contains(result.Errors, error => error.Field == "moduleScope");
        Assert.Contains(result.Errors, error => error.Field == "exposedModule");
        Assert.Contains(result.Errors, error => error.Field == "allowedOrigins");
        Assert.Contains(result.Errors, error => error.Field == "permissions");
        Assert.Contains(result.Errors, error => error.Field == "widgets");
    }

    [Fact]
    public void Validate_rejects_invalid_urls()
    {
        var manifest = ValidManifest() with
        {
            RemoteEntryUrl = "ftp://internal.example.test/remoteEntry.js",
            AllowedOrigins =
            [
                "https://internal.example.test/procurement",
                "not-a-url"
            ]
        };

        var result = _validator.Validate(manifest);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Field == "remoteEntryUrl");
        Assert.Contains(result.Errors, error =>
            error.Field == "allowedOrigins"
            && error.Message.Contains("must not include a path", StringComparison.Ordinal));
        Assert.Contains(result.Errors, error =>
            error.Field == "allowedOrigins"
            && error.Message.Contains("absolute HTTP or HTTPS origin", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_rejects_remote_entry_url_when_origin_is_not_allowed()
    {
        var manifest = ValidManifest() with
        {
            RemoteEntryUrl = "https://procurement.internal.example.test/remoteEntry.js",
            AllowedOrigins = ["https://platform.internal.example.test"]
        };

        var result = _validator.Validate(manifest);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.Field == "remoteEntryUrl"
            && error.Message.Contains("origin must be listed", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_rejects_invalid_module_metadata()
    {
        var manifest = ValidManifest() with
        {
            ModuleScope = "bad scope",
            ExposedModule = "App"
        };

        var result = _validator.Validate(manifest);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.Field == "moduleScope"
            && error.Message.Contains("must start with a letter", StringComparison.Ordinal));
        Assert.Contains(result.Errors, error =>
            error.Field == "exposedModule"
            && error.Message.Contains("invalid", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_rejects_invalid_permission_keys_and_duplicates()
    {
        var manifest = ValidManifest() with
        {
            Permissions =
            [
                "Procurement:Read",
                "purchase-requests:read",
                "purchase-requests:read"
            ]
        };

        var result = _validator.Validate(manifest);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.Field == "permissions"
            && error.Message.Contains("invalid", StringComparison.Ordinal));
        Assert.Contains(result.Errors, error =>
            error.Field == "permissions"
            && error.Message.Contains("duplicated", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_rejects_invalid_widget_keys_and_duplicates()
    {
        var manifest = ValidManifest() with
        {
            Widgets =
            [
                Widget(
                    WidgetKey: "Pending Approvals",
                    Name: "Pending approvals",
                    Description: "Requests waiting for approval.",
                    ExposedModule: "./widgets/PendingApprovals"),
                Widget(
                    WidgetKey: "my-requests",
                    Name: "My requests",
                    Description: "Recent purchase requests.",
                    ExposedModule: "./widgets/MyPurchaseRequests"),
                Widget(
                    WidgetKey: "my-requests",
                    Name: "My duplicate requests",
                    Description: "Duplicate key sample.",
                    ExposedModule: "./widgets/MyPurchaseRequests")
            ]
        };

        var result = _validator.Validate(manifest);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.Field == "widgets[0].widgetKey"
            && error.Message.Contains("invalid", StringComparison.Ordinal));
        Assert.Contains(result.Errors, error =>
            error.Field == "widgets[2].widgetKey"
            && error.Message.Contains("duplicated", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_rejects_invalid_widget_module_metadata()
    {
        var manifest = ValidManifest() with
        {
            Widgets =
            [
                Widget(
                    WidgetKey: "pending-approvals",
                    Name: "Pending approvals",
                    Description: "Requests waiting for approval.",
                    RemoteEntryUrl: "https://external.example.test/remoteEntry.js",
                    ModuleScope: "bad scope",
                    ExposedModule: "widgets/PendingApprovals",
                    DefaultWidth: 0,
                    DefaultHeight: -1,
                    RequiredPermission: "Bad Permission")
            ]
        };

        var result = _validator.Validate(manifest);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.Field == "widgets[0].remoteEntryUrl"
            && error.Message.Contains("origin must be listed", StringComparison.Ordinal));
        Assert.Contains(result.Errors, error =>
            error.Field == "widgets[0].moduleScope"
            && error.Message.Contains("must start with a letter", StringComparison.Ordinal));
        Assert.Contains(result.Errors, error =>
            error.Field == "widgets[0].exposedModule"
            && error.Message.Contains("invalid", StringComparison.Ordinal));
        Assert.Contains(result.Errors, error => error.Field == "widgets[0].defaultWidth");
        Assert.Contains(result.Errors, error => error.Field == "widgets[0].defaultHeight");
        Assert.Contains(result.Errors, error => error.Field == "widgets[0].requiredPermission");
    }

    [Fact]
    public void Validate_accepts_widget_required_app_keys()
    {
        var manifest = ValidManifest() with
        {
            Widgets =
            [
                Widget(
                    WidgetKey: "cross-app-overview",
                    Name: "Cross-app overview",
                    Description: "Combines procurement and finance signals.",
                    RequiredAppKeys: ["procurement", "finance"])
            ]
        };

        var result = _validator.Validate(manifest);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_rejects_invalid_widget_required_app_keys()
    {
        var manifest = ValidManifest() with
        {
            Widgets =
            [
                Widget(
                    WidgetKey: "cross-app-overview",
                    Name: "Cross-app overview",
                    Description: "Combines procurement and finance signals.",
                    RequiredAppKeys: ["Finance", "finance", "finance", " "])
            ]
        };

        var result = _validator.Validate(manifest);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.Field == "widgets[0].requiredAppKeys"
            && error.Message.Contains("invalid", StringComparison.Ordinal));
        Assert.Contains(result.Errors, error =>
            error.Field == "widgets[0].requiredAppKeys"
            && error.Message.Contains("duplicated", StringComparison.Ordinal));
        Assert.Contains(result.Errors, error =>
            error.Field == "widgets[0].requiredAppKeys"
            && error.Message.Contains("empty", StringComparison.Ordinal));
    }

    private static AppManifestDto ValidManifest() =>
        new(
            AppKey: "procurement",
            Name: "Procurement",
            Version: "0.1.0",
            Description: "Manage purchase requests and approvals.",
            RemoteEntryUrl: "http://127.0.0.1:5174/remoteEntry.js",
            ModuleScope: "procurement",
            ExposedModule: "./App",
            AllowedOrigins: ["http://127.0.0.1:5174"],
            Permissions:
            [
                "purchase-requests:read",
                "purchase-requests:approve"
            ],
            Widgets:
            [
                Widget(
                    WidgetKey: "pending-approvals",
                    Name: "Pending approvals",
                    Description: "Requests waiting for approval.",
                    ExposedModule: "./widgets/PendingApprovals"),
                Widget(
                    WidgetKey: "my-requests",
                    Name: "My requests",
                    Description: "Recent purchase requests.",
                    ExposedModule: "./widgets/MyPurchaseRequests")
            ]);

    private static AppManifestWidgetDto Widget(
        string WidgetKey,
        string Name,
        string Description,
        string RemoteEntryUrl = "http://127.0.0.1:5174/remoteEntry.js",
        string ModuleScope = "procurement",
        string ExposedModule = "./widgets/PendingApprovals",
        int? DefaultWidth = 4,
        int? DefaultHeight = 3,
        string RequiredPermission = "purchase-requests:read",
        string ConfigSchema = "{}",
        IReadOnlyCollection<string>? RequiredAppKeys = null) =>
        new(
            WidgetKey,
            Name,
            Description,
            RemoteEntryUrl,
            ModuleScope,
            ExposedModule,
            DefaultWidth,
            DefaultHeight,
            RequiredPermission,
            ConfigSchema,
            RequiredAppKeys);
}
