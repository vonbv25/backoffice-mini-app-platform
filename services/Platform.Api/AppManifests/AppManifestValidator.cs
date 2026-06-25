using System.Text.RegularExpressions;

namespace Platform.Api.AppManifests;

public sealed partial class AppManifestValidator
{
    public AppManifestValidationResult Validate(AppManifestDto? manifest)
    {
        if (manifest is null)
        {
            return new AppManifestValidationResult([
                new AppManifestValidationError("manifest", "Manifest is required.")
            ]);
        }

        var errors = new List<AppManifestValidationError>();

        ValidateRequiredText(errors, "appKey", manifest.AppKey);
        ValidateRequiredText(errors, "name", manifest.Name);
        ValidateRequiredText(errors, "version", manifest.Version);
        ValidateRequiredText(errors, "description", manifest.Description);
        ValidateRequiredText(errors, "remoteEntryUrl", manifest.RemoteEntryUrl);
        ValidateRequiredText(errors, "moduleScope", manifest.ModuleScope);
        ValidateRequiredText(errors, "exposedModule", manifest.ExposedModule);
        ValidateRequiredCollection(errors, "allowedOrigins", manifest.AllowedOrigins);
        ValidateRequiredCollection(errors, "permissions", manifest.Permissions);
        ValidateRequiredCollection(errors, "widgets", manifest.Widgets);

        if (!string.IsNullOrWhiteSpace(manifest.AppKey) && !KeyRegex().IsMatch(manifest.AppKey))
        {
            errors.Add(new AppManifestValidationError(
                "appKey",
                "App key must use lowercase letters, numbers, dots, or hyphens, and start with a letter."));
        }

        ValidateModuleScope(errors, "moduleScope", manifest.ModuleScope);
        ValidateExposedModule(errors, "exposedModule", manifest.ExposedModule);

        var remoteEntryUri = ValidateRemoteEntryUrl(errors, "remoteEntryUrl", manifest.RemoteEntryUrl);
        var allowedOriginUris = ValidateAllowedOrigins(errors, manifest.AllowedOrigins);
        if (remoteEntryUri is not null && allowedOriginUris.Count > 0 && !allowedOriginUris.Any(uri => HasSameOrigin(uri, remoteEntryUri)))
        {
            errors.Add(new AppManifestValidationError(
                "remoteEntryUrl",
                "Remote entry URL origin must be listed in allowedOrigins."));
        }

        ValidatePermissionKeys(errors, "permissions", manifest.Permissions);
        ValidateWidgets(errors, manifest.Widgets, allowedOriginUris);

        return errors.Count == 0
            ? AppManifestValidationResult.Valid
            : new AppManifestValidationResult(errors);
    }

    private static void ValidateRequiredText(
        ICollection<AppManifestValidationError> errors,
        string field,
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(new AppManifestValidationError(field, $"{field} is required."));
        }
    }

    private static void ValidateRequiredCollection<T>(
        ICollection<AppManifestValidationError> errors,
        string field,
        IReadOnlyCollection<T>? value)
    {
        if (value is null || value.Count == 0)
        {
            errors.Add(new AppManifestValidationError(field, $"{field} must contain at least one item."));
        }
    }

    private static Uri? ValidateRemoteEntryUrl(
        ICollection<AppManifestValidationError> errors,
        string field,
        string? remoteEntryUrl)
    {
        if (string.IsNullOrWhiteSpace(remoteEntryUrl))
        {
            return null;
        }

        if (!Uri.TryCreate(remoteEntryUrl, UriKind.Absolute, out var remoteEntryUri) || !IsHttpUrl(remoteEntryUri))
        {
            errors.Add(new AppManifestValidationError(
                field,
                $"{field} must be an absolute HTTP or HTTPS URL."));

            return null;
        }

        if (!string.IsNullOrEmpty(remoteEntryUri.Fragment))
        {
            errors.Add(new AppManifestValidationError(
                field,
                $"{field} must not include a URL fragment."));
        }

        return remoteEntryUri;
    }

    private static IReadOnlyCollection<Uri> ValidateAllowedOrigins(
        ICollection<AppManifestValidationError> errors,
        IReadOnlyCollection<string>? allowedOrigins)
    {
        if (allowedOrigins is null)
        {
            return [];
        }

        var validOrigins = new List<Uri>();
        var seenOrigins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var allowedOrigin in allowedOrigins)
        {
            if (string.IsNullOrWhiteSpace(allowedOrigin))
            {
                errors.Add(new AppManifestValidationError(
                    "allowedOrigins",
                    "allowedOrigins must not contain empty values."));

                continue;
            }

            if (!Uri.TryCreate(allowedOrigin, UriKind.Absolute, out var originUri) || !IsHttpUrl(originUri))
            {
                errors.Add(new AppManifestValidationError(
                    "allowedOrigins",
                    $"Allowed origin '{allowedOrigin}' must be an absolute HTTP or HTTPS origin."));

                continue;
            }

            if (!IsOriginOnly(originUri))
            {
                errors.Add(new AppManifestValidationError(
                    "allowedOrigins",
                    $"Allowed origin '{allowedOrigin}' must not include a path, query string, or fragment."));

                continue;
            }

            var origin = originUri.GetLeftPart(UriPartial.Authority);
            if (!seenOrigins.Add(origin))
            {
                errors.Add(new AppManifestValidationError(
                    "allowedOrigins",
                    $"Allowed origin '{allowedOrigin}' is duplicated."));

                continue;
            }

            validOrigins.Add(originUri);
        }

        return validOrigins;
    }

    private static void ValidatePermissionKeys(
        ICollection<AppManifestValidationError> errors,
        string field,
        IReadOnlyCollection<string>? permissions)
    {
        if (permissions is null)
        {
            return;
        }

        var seenPermissions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var permission in permissions)
        {
            if (string.IsNullOrWhiteSpace(permission))
            {
                errors.Add(new AppManifestValidationError(
                    field,
                    $"{field} must not contain empty values."));

                continue;
            }

            if (!PermissionKeyRegex().IsMatch(permission))
            {
                errors.Add(new AppManifestValidationError(
                    field,
                    $"Permission key '{permission}' is invalid."));
            }

            if (!seenPermissions.Add(permission))
            {
                errors.Add(new AppManifestValidationError(
                    field,
                    $"Permission key '{permission}' is duplicated."));
            }
        }
    }

    private static void ValidateModuleScope(
        ICollection<AppManifestValidationError> errors,
        string field,
        string? moduleScope)
    {
        if (!string.IsNullOrWhiteSpace(moduleScope) && !ModuleScopeRegex().IsMatch(moduleScope))
        {
            errors.Add(new AppManifestValidationError(
                field,
                $"{field} must start with a letter and contain only letters, numbers, underscores, or hyphens."));
        }
    }

    private static void ValidateExposedModule(
        ICollection<AppManifestValidationError> errors,
        string field,
        string? exposedModule)
    {
        if (!string.IsNullOrWhiteSpace(exposedModule) && !ModuleSpecifierRegex().IsMatch(exposedModule))
        {
            errors.Add(new AppManifestValidationError(
                field,
                $"Exposed module '{exposedModule}' is invalid."));
        }
    }

    private static void ValidateWidgets(
        ICollection<AppManifestValidationError> errors,
        IReadOnlyCollection<AppManifestWidgetDto>? widgets,
        IReadOnlyCollection<Uri> allowedOriginUris)
    {
        if (widgets is null)
        {
            return;
        }

        var seenWidgetKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var (widget, index) in widgets.Select((widget, index) => (widget, index)))
        {
            var fieldPrefix = $"widgets[{index}]";

            ValidateRequiredText(errors, $"{fieldPrefix}.widgetKey", widget.WidgetKey);
            ValidateRequiredText(errors, $"{fieldPrefix}.name", widget.Name);
            ValidateRequiredText(errors, $"{fieldPrefix}.description", widget.Description);
            ValidateRequiredText(errors, $"{fieldPrefix}.remoteEntryUrl", widget.RemoteEntryUrl);
            ValidateRequiredText(errors, $"{fieldPrefix}.moduleScope", widget.ModuleScope);
            ValidateRequiredText(errors, $"{fieldPrefix}.exposedModule", widget.ExposedModule);
            ValidateRequiredText(errors, $"{fieldPrefix}.requiredPermission", widget.RequiredPermission);
            ValidateRequiredText(errors, $"{fieldPrefix}.configSchema", widget.ConfigSchema);

            if (!string.IsNullOrWhiteSpace(widget.WidgetKey) && !KeyRegex().IsMatch(widget.WidgetKey))
            {
                errors.Add(new AppManifestValidationError(
                    $"{fieldPrefix}.widgetKey",
                    $"Widget key '{widget.WidgetKey}' is invalid."));
            }

            if (!string.IsNullOrWhiteSpace(widget.WidgetKey) && !seenWidgetKeys.Add(widget.WidgetKey))
            {
                errors.Add(new AppManifestValidationError(
                    $"{fieldPrefix}.widgetKey",
                    $"Widget key '{widget.WidgetKey}' is duplicated."));
            }

            var widgetRemoteEntryUri = ValidateRemoteEntryUrl(
                errors,
                $"{fieldPrefix}.remoteEntryUrl",
                widget.RemoteEntryUrl);
            if (widgetRemoteEntryUri is not null
                && allowedOriginUris.Count > 0
                && !allowedOriginUris.Any(uri => HasSameOrigin(uri, widgetRemoteEntryUri)))
            {
                errors.Add(new AppManifestValidationError(
                    $"{fieldPrefix}.remoteEntryUrl",
                    "Widget remote entry URL origin must be listed in allowedOrigins."));
            }

            ValidateModuleScope(errors, $"{fieldPrefix}.moduleScope", widget.ModuleScope);
            ValidateExposedModule(errors, $"{fieldPrefix}.exposedModule", widget.ExposedModule);

            if (widget.DefaultWidth is null || widget.DefaultWidth <= 0)
            {
                errors.Add(new AppManifestValidationError(
                    $"{fieldPrefix}.defaultWidth",
                    "defaultWidth must be greater than zero."));
            }

            if (widget.DefaultHeight is null || widget.DefaultHeight <= 0)
            {
                errors.Add(new AppManifestValidationError(
                    $"{fieldPrefix}.defaultHeight",
                    "defaultHeight must be greater than zero."));
            }

            if (!string.IsNullOrWhiteSpace(widget.RequiredPermission) && !PermissionKeyRegex().IsMatch(widget.RequiredPermission))
            {
                errors.Add(new AppManifestValidationError(
                    $"{fieldPrefix}.requiredPermission",
                    $"Permission key '{widget.RequiredPermission}' is invalid."));
            }

            ValidateRequiredAppKeys(errors, $"{fieldPrefix}.requiredAppKeys", widget.RequiredAppKeys);
        }
    }

    private static void ValidateRequiredAppKeys(
        ICollection<AppManifestValidationError> errors,
        string field,
        IReadOnlyCollection<string>? requiredAppKeys)
    {
        if (requiredAppKeys is null)
        {
            return;
        }

        if (requiredAppKeys.Count == 0)
        {
            errors.Add(new AppManifestValidationError(
                field,
                "requiredAppKeys must be omitted or contain at least one app key."));
            return;
        }

        var seenAppKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var requiredAppKey in requiredAppKeys)
        {
            if (string.IsNullOrWhiteSpace(requiredAppKey))
            {
                errors.Add(new AppManifestValidationError(
                    field,
                    "requiredAppKeys must not contain empty values."));

                continue;
            }

            if (!KeyRegex().IsMatch(requiredAppKey))
            {
                errors.Add(new AppManifestValidationError(
                    field,
                    $"Required app key '{requiredAppKey}' is invalid."));
            }

            if (!seenAppKeys.Add(requiredAppKey))
            {
                errors.Add(new AppManifestValidationError(
                    field,
                    $"Required app key '{requiredAppKey}' is duplicated."));
            }
        }
    }

    private static bool IsHttpUrl(Uri uri) =>
        (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        && string.IsNullOrEmpty(uri.UserInfo);

    private static bool IsOriginOnly(Uri uri) =>
        uri.AbsolutePath == "/" && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);

    private static bool HasSameOrigin(Uri originUri, Uri uri) =>
        string.Equals(originUri.Scheme, uri.Scheme, StringComparison.OrdinalIgnoreCase)
        && string.Equals(originUri.Host, uri.Host, StringComparison.OrdinalIgnoreCase)
        && originUri.Port == uri.Port;

    [GeneratedRegex("^[a-z][a-z0-9]*(?:[.-][a-z0-9]+)*$")]
    private static partial Regex KeyRegex();

    [GeneratedRegex("^[a-z][a-z0-9]*(?:[._:-][a-z0-9]+)*$")]
    private static partial Regex PermissionKeyRegex();

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_-]*$")]
    private static partial Regex ModuleScopeRegex();

    [GeneratedRegex("^\\./[A-Za-z][A-Za-z0-9./_-]*$")]
    private static partial Regex ModuleSpecifierRegex();
}
