using Platform.Api.Authentication;
using Platform.Api.Authorization;

namespace Platform.Api.Tenants;

public static class TenantEndpoints
{
    public static IEndpointRouteBuilder MapTenantEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/admin/tenants", ListTenantsAsync);
        app.MapGet("/admin/tenants/{businessUnitId:guid}/apps", ListTenantAppsAsync);
        app.MapPut("/admin/tenants/{businessUnitId:guid}/apps/{appId:guid}/availability", UpdateTenantAppAvailabilityAsync);
        app.MapGet("/admin/tenants/{businessUnitId:guid}/widgets", ListTenantWidgetsAsync);
        app.MapPut("/admin/tenants/{businessUnitId:guid}/widgets/{widgetId:guid}/availability", UpdateTenantWidgetAvailabilityAsync);
        app.MapGet("/admin/tenants/{businessUnitId:guid}/branding", GetTenantBrandingAsync);
        app.MapPut("/admin/tenants/{businessUnitId:guid}/branding", UpdateTenantBrandingAsync);
        app.MapGet("/admin/tenants/{businessUnitId:guid}/announcement", GetTenantAnnouncementAsync);
        app.MapPut("/admin/tenants/{businessUnitId:guid}/announcement", UpdateTenantAnnouncementAsync);
        app.MapGet("/tenant-shell-settings", GetShellSettingsAsync);

        return app;
    }

    private static async Task<IResult> ListTenantsAsync(
        TenantAdministrationService service,
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await ResolveUserAsync(resolver, httpContext, cancellationToken);
        if (user.Result is not null)
        {
            return user.Result;
        }

        return ToResult(await service.ListManageableTenantsAsync(user.Context!, cancellationToken));
    }

    private static async Task<IResult> ListTenantAppsAsync(
        Guid businessUnitId,
        TenantAdministrationService service,
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await ResolveUserAsync(resolver, httpContext, cancellationToken);
        if (user.Result is not null)
        {
            return user.Result;
        }

        return ToResult(await service.ListAppsAsync(businessUnitId, user.Context!, cancellationToken));
    }

    private static async Task<IResult> UpdateTenantAppAvailabilityAsync(
        Guid businessUnitId,
        Guid appId,
        UpdateTenantAvailabilityRequest request,
        TenantAdministrationService service,
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await ResolveUserAsync(resolver, httpContext, cancellationToken);
        if (user.Result is not null)
        {
            return user.Result;
        }

        return ToResult(await service.UpdateAppAvailabilityAsync(
            businessUnitId,
            appId,
            request,
            user.Context!,
            cancellationToken));
    }

    private static async Task<IResult> ListTenantWidgetsAsync(
        Guid businessUnitId,
        TenantAdministrationService service,
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await ResolveUserAsync(resolver, httpContext, cancellationToken);
        if (user.Result is not null)
        {
            return user.Result;
        }

        return ToResult(await service.ListWidgetsAsync(businessUnitId, user.Context!, cancellationToken));
    }

    private static async Task<IResult> UpdateTenantWidgetAvailabilityAsync(
        Guid businessUnitId,
        Guid widgetId,
        UpdateTenantAvailabilityRequest request,
        TenantAdministrationService service,
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await ResolveUserAsync(resolver, httpContext, cancellationToken);
        if (user.Result is not null)
        {
            return user.Result;
        }

        return ToResult(await service.UpdateWidgetAvailabilityAsync(
            businessUnitId,
            widgetId,
            request,
            user.Context!,
            cancellationToken));
    }

    private static async Task<IResult> GetTenantBrandingAsync(
        Guid businessUnitId,
        TenantAdministrationService service,
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await ResolveUserAsync(resolver, httpContext, cancellationToken);
        if (user.Result is not null)
        {
            return user.Result;
        }

        return ToResult(await service.GetBrandingAsync(businessUnitId, user.Context!, cancellationToken));
    }

    private static async Task<IResult> UpdateTenantBrandingAsync(
        Guid businessUnitId,
        TenantBrandingSettingsRequest request,
        TenantAdministrationService service,
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await ResolveUserAsync(resolver, httpContext, cancellationToken);
        if (user.Result is not null)
        {
            return user.Result;
        }

        return ToResult(await service.UpdateBrandingAsync(
            businessUnitId,
            request,
            user.Context!,
            cancellationToken));
    }

    private static async Task<IResult> GetTenantAnnouncementAsync(
        Guid businessUnitId,
        TenantAdministrationService service,
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await ResolveUserAsync(resolver, httpContext, cancellationToken);
        if (user.Result is not null)
        {
            return user.Result;
        }

        return ToResult(await service.GetAnnouncementAsync(businessUnitId, user.Context!, cancellationToken));
    }

    private static async Task<IResult> UpdateTenantAnnouncementAsync(
        Guid businessUnitId,
        TenantAnnouncementRequest request,
        TenantAdministrationService service,
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await ResolveUserAsync(resolver, httpContext, cancellationToken);
        if (user.Result is not null)
        {
            return user.Result;
        }

        return ToResult(await service.UpdateAnnouncementAsync(
            businessUnitId,
            request,
            user.Context!,
            cancellationToken));
    }

    private static async Task<IResult> GetShellSettingsAsync(
        TenantAdministrationService service,
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await ResolveUserAsync(resolver, httpContext, cancellationToken);
        if (user.Result is not null)
        {
            return user.Result;
        }

        return Results.Ok(await service.GetShellSettingsAsync(user.Context!, cancellationToken));
    }

    private static async Task<(CurrentUserContext? Context, IResult? Result)> ResolveUserAsync(
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await resolver.ResolveAsync(httpContext, cancellationToken);
        return resolution.Status == CurrentUserContextResolutionStatus.Success && resolution.UserContext is not null
            ? (resolution.UserContext, null)
            : (null, resolution.ToProblemResult());
    }

    private static IResult ToResult<T>(TenantOperationResult<T> result) =>
        result.Status switch
        {
            TenantOperationStatus.Success => Results.Ok(result.Value),
            TenantOperationStatus.Forbidden => Results.Problem(
                title: "Tenant admin access required.",
                detail: "The current user can manage only assigned tenants.",
                statusCode: StatusCodes.Status403Forbidden),
            TenantOperationStatus.BusinessUnitNotFound => Results.Problem(
                title: "Business unit was not found.",
                statusCode: StatusCodes.Status404NotFound),
            TenantOperationStatus.AppNotFound => Results.Problem(
                title: "App catalog item was not found.",
                statusCode: StatusCodes.Status404NotFound),
            TenantOperationStatus.AppNotInstalled => Results.Problem(
                title: "App must be installed before it can be enabled for this tenant.",
                statusCode: StatusCodes.Status409Conflict),
            TenantOperationStatus.WidgetNotFound => Results.Problem(
                title: "Widget was not found.",
                statusCode: StatusCodes.Status404NotFound),
            TenantOperationStatus.Invalid => Results.ValidationProblem(result.Errors ?? new Dictionary<string, string[]>()),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
}
