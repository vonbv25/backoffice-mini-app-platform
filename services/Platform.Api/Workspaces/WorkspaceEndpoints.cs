using Platform.Api.Authentication;
using Platform.Api.Authorization;

namespace Platform.Api.Workspaces;

public static class WorkspaceEndpoints
{
    public static IEndpointRouteBuilder MapWorkspaceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/workspaces", ListAsync);
        app.MapPost("/workspaces", CreateAsync);
        app.MapGet("/workspaces/home", GetHomeAsync);
        app.MapPut("/workspaces/{workspaceId:guid}/home", SetHomeAsync);
        app.MapGet("/workspaces/{workspaceId:guid}", GetAsync);
        app.MapPatch("/workspaces/{workspaceId:guid}", UpdateAsync);
        app.MapDelete("/workspaces/{workspaceId:guid}", DeleteAsync);
        app.MapPost("/workspaces/{workspaceId:guid}/share", ShareAsync);
        app.MapDelete("/workspaces/{workspaceId:guid}/share/{shareId:guid}", DeleteShareAsync);
        app.MapPost("/workspaces/{workspaceId:guid}/widgets", AddWidgetAsync);
        app.MapPatch("/workspaces/{workspaceId:guid}/widgets/{workspaceWidgetId:guid}", UpdateWidgetAsync);
        app.MapDelete("/workspaces/{workspaceId:guid}/widgets/{workspaceWidgetId:guid}", DeleteWidgetAsync);

        return app;
    }

    private static async Task<IResult> ListAsync(
        WorkspaceService workspaceService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await ResolveCurrentUserAsync(currentUserContextResolver, httpContext, cancellationToken);
        if (resolution is { UserContext: null, Problem: not null })
        {
            return resolution.Problem;
        }

        var result = await workspaceService.ListAsync(resolution.UserContext!, cancellationToken);
        return Results.Ok(result.Workspaces ?? []);
    }

    private static async Task<IResult> CreateAsync(
        CreateWorkspaceRequest request,
        WorkspaceService workspaceService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await ResolveCurrentUserAsync(currentUserContextResolver, httpContext, cancellationToken);
        if (resolution is { UserContext: null, Problem: not null })
        {
            return resolution.Problem;
        }

        var result = await workspaceService.CreateAsync(request, resolution.UserContext!, cancellationToken);
        return result.Status == WorkspaceResultStatus.Success
            ? Results.Created($"/workspaces/{result.Workspace!.Id}", result.Workspace)
            : ToProblemResult(result);
    }

    private static async Task<IResult> GetAsync(
        Guid workspaceId,
        WorkspaceService workspaceService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await ResolveCurrentUserAsync(currentUserContextResolver, httpContext, cancellationToken);
        if (resolution is { UserContext: null, Problem: not null })
        {
            return resolution.Problem;
        }

        var result = await workspaceService.GetAsync(workspaceId, resolution.UserContext!, cancellationToken);
        return result.Status == WorkspaceResultStatus.Success
            ? Results.Ok(result.Workspace)
            : ToProblemResult(result);
    }

    private static async Task<IResult> GetHomeAsync(
        WorkspaceService workspaceService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await ResolveCurrentUserAsync(currentUserContextResolver, httpContext, cancellationToken);
        if (resolution is { UserContext: null, Problem: not null })
        {
            return resolution.Problem;
        }

        var result = await workspaceService.GetHomeAsync(resolution.UserContext!, cancellationToken);
        return result.Status == WorkspaceResultStatus.Success
            ? Results.Ok(result.Workspace)
            : Results.Ok(null);
    }

    private static async Task<IResult> SetHomeAsync(
        Guid workspaceId,
        WorkspaceService workspaceService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await ResolveCurrentUserAsync(currentUserContextResolver, httpContext, cancellationToken);
        if (resolution is { UserContext: null, Problem: not null })
        {
            return resolution.Problem;
        }

        var result = await workspaceService.SetHomeAsync(workspaceId, resolution.UserContext!, cancellationToken);
        return result.Status == WorkspaceResultStatus.Success
            ? Results.Ok(result.Workspace)
            : ToProblemResult(result);
    }

    private static async Task<IResult> UpdateAsync(
        Guid workspaceId,
        UpdateWorkspaceRequest request,
        WorkspaceService workspaceService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await ResolveCurrentUserAsync(currentUserContextResolver, httpContext, cancellationToken);
        if (resolution is { UserContext: null, Problem: not null })
        {
            return resolution.Problem;
        }

        var result = await workspaceService.UpdateAsync(
            workspaceId,
            request,
            resolution.UserContext!,
            cancellationToken);

        return result.Status == WorkspaceResultStatus.Success
            ? Results.Ok(result.Workspace)
            : ToProblemResult(result);
    }

    private static async Task<IResult> DeleteAsync(
        Guid workspaceId,
        WorkspaceService workspaceService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await ResolveCurrentUserAsync(currentUserContextResolver, httpContext, cancellationToken);
        if (resolution is { UserContext: null, Problem: not null })
        {
            return resolution.Problem;
        }

        var result = await workspaceService.DeleteAsync(workspaceId, resolution.UserContext!, cancellationToken);
        return result.Status == WorkspaceResultStatus.Success
            ? Results.NoContent()
            : ToProblemResult(result);
    }

    private static async Task<IResult> ShareAsync(
        Guid workspaceId,
        ShareWorkspaceRequest request,
        WorkspaceService workspaceService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await ResolveCurrentUserAsync(currentUserContextResolver, httpContext, cancellationToken);
        if (resolution is { UserContext: null, Problem: not null })
        {
            return resolution.Problem;
        }

        var result = await workspaceService.ShareAsync(
            workspaceId,
            request,
            resolution.UserContext!,
            cancellationToken);

        return result.Status == WorkspaceResultStatus.Success
            ? Results.Ok(result.Workspace)
            : ToProblemResult(result);
    }

    private static async Task<IResult> DeleteShareAsync(
        Guid workspaceId,
        Guid shareId,
        WorkspaceService workspaceService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await ResolveCurrentUserAsync(currentUserContextResolver, httpContext, cancellationToken);
        if (resolution is { UserContext: null, Problem: not null })
        {
            return resolution.Problem;
        }

        var result = await workspaceService.DeleteShareAsync(
            workspaceId,
            shareId,
            resolution.UserContext!,
            cancellationToken);

        return result.Status == WorkspaceResultStatus.Success
            ? Results.Ok(result.Workspace)
            : ToProblemResult(result);
    }

    private static async Task<IResult> AddWidgetAsync(
        Guid workspaceId,
        AddWorkspaceWidgetRequest request,
        WorkspaceService workspaceService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await ResolveCurrentUserAsync(currentUserContextResolver, httpContext, cancellationToken);
        if (resolution is { UserContext: null, Problem: not null })
        {
            return resolution.Problem;
        }

        var result = await workspaceService.AddWidgetAsync(
            workspaceId,
            request,
            resolution.UserContext!,
            cancellationToken);

        return result.Status == WorkspaceResultStatus.Success
            ? Results.Created($"/workspaces/{workspaceId}/widgets/{result.Widget!.Id}", result.Widget)
            : ToProblemResult(result);
    }

    private static async Task<IResult> UpdateWidgetAsync(
        Guid workspaceId,
        Guid workspaceWidgetId,
        UpdateWorkspaceWidgetRequest request,
        WorkspaceService workspaceService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await ResolveCurrentUserAsync(currentUserContextResolver, httpContext, cancellationToken);
        if (resolution is { UserContext: null, Problem: not null })
        {
            return resolution.Problem;
        }

        var result = await workspaceService.UpdateWidgetAsync(
            workspaceId,
            workspaceWidgetId,
            request,
            resolution.UserContext!,
            cancellationToken);

        return result.Status == WorkspaceResultStatus.Success
            ? Results.Ok(result.Widget)
            : ToProblemResult(result);
    }

    private static async Task<IResult> DeleteWidgetAsync(
        Guid workspaceId,
        Guid workspaceWidgetId,
        WorkspaceService workspaceService,
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await ResolveCurrentUserAsync(currentUserContextResolver, httpContext, cancellationToken);
        if (resolution is { UserContext: null, Problem: not null })
        {
            return resolution.Problem;
        }

        var result = await workspaceService.DeleteWidgetAsync(
            workspaceId,
            workspaceWidgetId,
            resolution.UserContext!,
            cancellationToken);

        return result.Status == WorkspaceResultStatus.Success
            ? Results.NoContent()
            : ToProblemResult(result);
    }

    private static async Task<ResolvedCurrentUser> ResolveCurrentUserAsync(
        ICurrentUserContextResolver currentUserContextResolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
        return resolution.Status == CurrentUserContextResolutionStatus.Success && resolution.UserContext is not null
            ? new ResolvedCurrentUser(resolution.UserContext, null)
            : new ResolvedCurrentUser(null, resolution.ToProblemResult());
    }

    private static IResult ToProblemResult(WorkspaceResult result) =>
        result.Status switch
        {
            WorkspaceResultStatus.NotFound => Results.Problem(
                title: "Workspace was not found.",
                detail: "The requested workspace or workspace widget does not exist.",
                statusCode: StatusCodes.Status404NotFound),
            WorkspaceResultStatus.Forbidden => Results.Problem(
                title: "Workspace access is not allowed.",
                detail: "The current user does not have access to edit or view this workspace.",
                statusCode: StatusCodes.Status403Forbidden),
            WorkspaceResultStatus.WidgetUnavailable => Results.Problem(
                title: "Widget is not available.",
                detail: "The widget is not available to the current user. Add every required app to My Apps first.",
                statusCode: StatusCodes.Status403Forbidden),
            WorkspaceResultStatus.Invalid => Results.ValidationProblem(result.Errors ?? []),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };

    private sealed record ResolvedCurrentUser(
        CurrentUserContext? UserContext,
        IResult? Problem);
}
