using Procurement.Api.Authentication;
using Procurement.Api.Authorization;

namespace Procurement.Api.PurchaseRequests;

public static class PurchaseRequestEndpoints
{
    public static IEndpointRouteBuilder MapPurchaseRequestEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/purchase-requests", ListAsync);
        app.MapGet("/purchase-requests/{id:guid}", GetAsync);
        app.MapPost("/purchase-requests", CreateAsync);
        app.MapPost("/purchase-requests/{id:guid}/submit", SubmitAsync);
        app.MapPost("/purchase-requests/{id:guid}/approve", ApproveAsync);
        app.MapPost("/purchase-requests/{id:guid}/reject", RejectAsync);

        return app;
    }

    public static async Task<IResult> ListAsync(
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        PurchaseRequestService purchaseRequestService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await AuthorizeAsync(
            httpContext,
            tokenValidator,
            ProcurementPermissions.View,
            cancellationToken);
        if (authorizationResult.Status != ProcurementAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        var purchaseRequests = await purchaseRequestService.ListAsync(
            authorizationResult.Context!,
            cancellationToken);

        return Results.Ok(purchaseRequests);
    }

    public static async Task<IResult> GetAsync(
        Guid id,
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        PurchaseRequestService purchaseRequestService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await AuthorizeAsync(
            httpContext,
            tokenValidator,
            ProcurementPermissions.View,
            cancellationToken);
        if (authorizationResult.Status != ProcurementAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        var result = await purchaseRequestService.GetAsync(
            id,
            authorizationResult.Context!,
            cancellationToken);

        return ToPurchaseRequestResult(result);
    }

    public static async Task<IResult> CreateAsync(
        CreatePurchaseRequestRequest request,
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        PurchaseRequestService purchaseRequestService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await AuthorizeAsync(
            httpContext,
            tokenValidator,
            ProcurementPermissions.CreateRequest,
            cancellationToken);
        if (authorizationResult.Status != ProcurementAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        var result = await purchaseRequestService.CreateAsync(
            request,
            authorizationResult.Context!,
            cancellationToken);

        return result.Status == PurchaseRequestResultStatus.Success
            ? Results.Created($"/purchase-requests/{result.PurchaseRequest!.Id}", result.PurchaseRequest)
            : ToPurchaseRequestResult(result);
    }

    public static async Task<IResult> SubmitAsync(
        Guid id,
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        PurchaseRequestService purchaseRequestService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await AuthorizeAsync(
            httpContext,
            tokenValidator,
            ProcurementPermissions.CreateRequest,
            cancellationToken);
        if (authorizationResult.Status != ProcurementAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        var result = await purchaseRequestService.SubmitAsync(
            id,
            authorizationResult.Context!,
            cancellationToken);

        return ToPurchaseRequestResult(result);
    }

    public static Task<IResult> ApproveAsync(
        Guid id,
        PurchaseRequestDecisionRequest? request,
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        PurchaseRequestService purchaseRequestService,
        CancellationToken cancellationToken) =>
        DecideAsync(
            id,
            request,
            httpContext,
            tokenValidator,
            purchaseRequestService,
            isApproval: true,
            cancellationToken);

    public static Task<IResult> RejectAsync(
        Guid id,
        PurchaseRequestDecisionRequest? request,
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        PurchaseRequestService purchaseRequestService,
        CancellationToken cancellationToken) =>
        DecideAsync(
            id,
            request,
            httpContext,
            tokenValidator,
            purchaseRequestService,
            isApproval: false,
            cancellationToken);

    private static async Task<IResult> DecideAsync(
        Guid id,
        PurchaseRequestDecisionRequest? request,
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        PurchaseRequestService purchaseRequestService,
        bool isApproval,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await AuthorizeAsync(
            httpContext,
            tokenValidator,
            ProcurementPermissions.ApproveRequest,
            cancellationToken);
        if (authorizationResult.Status != ProcurementAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        var result = isApproval
            ? await purchaseRequestService.ApproveAsync(id, request, authorizationResult.Context!, cancellationToken)
            : await purchaseRequestService.RejectAsync(id, request, authorizationResult.Context!, cancellationToken);

        return ToPurchaseRequestResult(result);
    }

    private static Task<ProcurementAuthorizationResult> AuthorizeAsync(
        HttpContext httpContext,
        ProcurementAppTokenValidator tokenValidator,
        string requiredPermission,
        CancellationToken cancellationToken) =>
        ProcurementAuthorization.RequirePermissionAsync(
            httpContext,
            tokenValidator,
            requiredPermission,
            cancellationToken);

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

    private static IResult ToPurchaseRequestResult(PurchaseRequestResult result) =>
        result.Status switch
        {
            PurchaseRequestResultStatus.Success => Results.Ok(result.PurchaseRequest),
            PurchaseRequestResultStatus.NotFound => Results.Problem(
                title: "Purchase request was not found.",
                detail: result.Error,
                statusCode: StatusCodes.Status404NotFound),
            PurchaseRequestResultStatus.Forbidden => Results.Problem(
                title: "Purchase request action is not allowed.",
                detail: result.Error,
                statusCode: StatusCodes.Status403Forbidden),
            PurchaseRequestResultStatus.Conflict => Results.Problem(
                title: "Purchase request state does not allow this action.",
                detail: result.Error,
                statusCode: StatusCodes.Status409Conflict),
            PurchaseRequestResultStatus.Invalid => Results.ValidationProblem(result.ValidationErrors!),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
}
