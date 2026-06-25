using Platform.Api.Authentication;
using Platform.Api.Authorization;

namespace Platform.Api.Widgets;

public static class WidgetLibraryEndpoints
{
    public static IEndpointRouteBuilder MapWidgetLibraryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/widgets/library", ListAsync);
        app.MapGet("/widgets/platform/insights/data", GetPlatformInsightsAsync);

        return app;
    }

    private static async Task<IResult> ListAsync(
        WidgetLibraryService widgetLibraryService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
        if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
        {
            return resolution.ToProblemResult();
        }

        var widgets = await widgetLibraryService.ListAsync(resolution.UserContext, cancellationToken);
        return Results.Ok(widgets);
    }

    private static async Task<IResult> GetPlatformInsightsAsync(
        PlatformInsightsService platformInsightsService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
        if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
        {
            return resolution.ToProblemResult();
        }

        var insights = await platformInsightsService.GetAsync(
            resolution.UserContext,
            workspaceId,
            cancellationToken);
        return Results.Ok(insights);
    }
}
