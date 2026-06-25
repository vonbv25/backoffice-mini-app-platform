using DocumentTracking.Api.Authentication;
using DocumentTracking.Api.Authorization;

namespace DocumentTracking.Api.Widgets;

public static class DocumentWidgetDataEndpoints
{
    public static IEndpointRouteBuilder MapDocumentWidgetDataEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/widgets/document-status/data", DocumentStatusAsync);
        app.MapGet("/widgets/document-aging/data", DocumentAgingAsync);

        return app;
    }

    public static async Task<IResult> DocumentStatusAsync(
        HttpContext httpContext,
        DocumentTrackingAppTokenValidator tokenValidator,
        DocumentWidgetDataService widgetDataService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await DocumentTrackingAuthorization.RequirePermissionAsync(
            httpContext,
            tokenValidator,
            DocumentTrackingPermissions.View,
            cancellationToken);
        if (authorizationResult.Status != DocumentTrackingAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        return Results.Ok(await widgetDataService.GetStatusSummaryAsync(
            authorizationResult.Context!,
            cancellationToken));
    }

    public static async Task<IResult> DocumentAgingAsync(
        HttpContext httpContext,
        DocumentTrackingAppTokenValidator tokenValidator,
        DocumentWidgetDataService widgetDataService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await DocumentTrackingAuthorization.RequirePermissionAsync(
            httpContext,
            tokenValidator,
            DocumentTrackingPermissions.View,
            cancellationToken);
        if (authorizationResult.Status != DocumentTrackingAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        return Results.Ok(await widgetDataService.GetAgingAsync(
            authorizationResult.Context!,
            cancellationToken));
    }

    private static IResult ToAuthorizationProblem(DocumentTrackingAuthorizationResult authorizationResult) =>
        authorizationResult.Status == DocumentTrackingAuthorizationStatus.Forbidden
            ? Results.Problem(
                title: "Document Tracking permission is required.",
                detail: authorizationResult.Error,
                statusCode: StatusCodes.Status403Forbidden)
            : Results.Problem(
                title: "Valid document tracking app token is required.",
                detail: authorizationResult.Error,
                statusCode: StatusCodes.Status401Unauthorized);
}
