using Platform.Api.Authentication;
using Platform.Api.Authorization;

namespace Platform.Api.Operations;

public static class OperationsEndpoints
{
    public static IEndpointRouteBuilder MapOperationsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/operations/overview", GetOverviewAsync);
        app.MapGet("/admin/tenants/{businessUnitId:guid}/workflows", ListTenantWorkflowsAsync);

        return app;
    }

    private static async Task<IResult> GetOverviewAsync(
        OperationsService service,
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await ResolveUserAsync(resolver, httpContext, cancellationToken);
        if (user.Result is not null)
        {
            return user.Result;
        }

        var overview = await service.GetOverviewAsync(user.Context!, cancellationToken);
        return overview is null
            ? Results.Problem(
                title: "Business unit context is required.",
                detail: "The current user is not assigned to a business unit.",
                statusCode: StatusCodes.Status409Conflict)
            : Results.Ok(overview);
    }

    private static async Task<IResult> ListTenantWorkflowsAsync(
        Guid businessUnitId,
        OperationsService service,
        ICurrentUserContextResolver resolver,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await ResolveUserAsync(resolver, httpContext, cancellationToken);
        if (user.Result is not null)
        {
            return user.Result;
        }

        var result = await service.ListWorkflowDefinitionsAsync(businessUnitId, user.Context!, cancellationToken);
        return result.Status switch
        {
            OperationsResultStatus.Success => Results.Ok(result.Value),
            OperationsResultStatus.Forbidden => Results.Problem(
                title: "Tenant admin access required.",
                detail: "The current user can manage workflows only for assigned tenants.",
                statusCode: StatusCodes.Status403Forbidden),
            OperationsResultStatus.NotFound => Results.Problem(
                title: "Business unit was not found.",
                statusCode: StatusCodes.Status404NotFound),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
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
}
