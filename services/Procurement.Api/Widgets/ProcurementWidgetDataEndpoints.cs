using Procurement.Api.Authentication;
using Procurement.Api.Authorization;

namespace Procurement.Api.Widgets;

public static class ProcurementWidgetDataEndpoints
{
    public static IEndpointRouteBuilder MapProcurementWidgetDataEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/widgets/pending-approvals/data", PendingApprovalsAsync);
        app.MapGet("/widgets/my-purchase-requests/data", MyPurchaseRequestsAsync);
        app.MapGet("/widgets/procurement-request-status/data", RequestStatusAsync);
        app.MapGet("/widgets/procurement-spend-trend/data", SpendTrendAsync);

        return app;
    }

    public static async Task<IResult> PendingApprovalsAsync(
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        ProcurementWidgetDataService widgetDataService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await ProcurementAuthorization.RequirePermissionAsync(
            httpContext,
            tokenValidator,
            ProcurementPermissions.ApproveRequest,
            cancellationToken);
        if (authorizationResult.Status != ProcurementAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        return Results.Ok(await widgetDataService.GetPendingApprovalsAsync(
            authorizationResult.Context!,
            cancellationToken));
    }

    public static async Task<IResult> MyPurchaseRequestsAsync(
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        ProcurementWidgetDataService widgetDataService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await ProcurementAuthorization.RequirePermissionAsync(
            httpContext,
            tokenValidator,
            ProcurementPermissions.View,
            cancellationToken);
        if (authorizationResult.Status != ProcurementAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        return Results.Ok(await widgetDataService.GetMyPurchaseRequestsAsync(
            authorizationResult.Context!,
            cancellationToken));
    }

    public static async Task<IResult> RequestStatusAsync(
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        ProcurementWidgetDataService widgetDataService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await ProcurementAuthorization.RequirePermissionAsync(
            httpContext,
            tokenValidator,
            ProcurementPermissions.View,
            cancellationToken);
        if (authorizationResult.Status != ProcurementAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        return Results.Ok(await widgetDataService.GetRequestStatusAsync(
            authorizationResult.Context!,
            cancellationToken));
    }

    public static async Task<IResult> SpendTrendAsync(
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        ProcurementWidgetDataService widgetDataService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await ProcurementAuthorization.RequirePermissionAsync(
            httpContext,
            tokenValidator,
            ProcurementPermissions.View,
            cancellationToken);
        if (authorizationResult.Status != ProcurementAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        return Results.Ok(await widgetDataService.GetSpendTrendAsync(
            authorizationResult.Context!,
            cancellationToken));
    }

    private static IResult ToAuthorizationProblem(ProcurementAuthorizationResult authorizationResult) =>
        authorizationResult.Status == ProcurementAuthorizationStatus.Forbidden
            ? Results.Problem(
                title: "Procurement permission is required.",
                detail: authorizationResult.Error,
                statusCode: StatusCodes.Status403Forbidden)
            : Results.Problem(
                title: "Valid procurement app token is required.",
                detail: authorizationResult.Error,
                statusCode: StatusCodes.Status401Unauthorized);
}
