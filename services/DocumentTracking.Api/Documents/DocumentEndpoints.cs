using DocumentTracking.Api.Authentication;
using DocumentTracking.Api.Authorization;

namespace DocumentTracking.Api.Documents;

public static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/documents", ListAsync);
        app.MapPost("/documents", CreateAsync);
        app.MapPatch("/documents/{id:guid}", UpdateAsync);

        return app;
    }

    public static async Task<IResult> ListAsync(
        HttpContext httpContext,
        DocumentTrackingAppTokenValidator tokenValidator,
        DocumentService documentService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await AuthorizeAsync(
            httpContext,
            tokenValidator,
            DocumentTrackingPermissions.View,
            cancellationToken);
        if (authorizationResult.Status != DocumentTrackingAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        var documents = await documentService.ListAsync(
            authorizationResult.Context!,
            cancellationToken);

        return Results.Ok(documents);
    }

    public static async Task<IResult> CreateAsync(
        CreateDocumentRequest request,
        HttpContext httpContext,
        DocumentTrackingAppTokenValidator tokenValidator,
        DocumentService documentService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await AuthorizeAsync(
            httpContext,
            tokenValidator,
            DocumentTrackingPermissions.CreateDocument,
            cancellationToken);
        if (authorizationResult.Status != DocumentTrackingAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        var result = await documentService.CreateAsync(
            request,
            authorizationResult.Context!,
            cancellationToken);

        return result.Status == DocumentResultStatus.Success
            ? Results.Created($"/documents/{result.Document!.Id}", result.Document)
            : ToDocumentResult(result);
    }

    public static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateDocumentRequest? request,
        HttpContext httpContext,
        DocumentTrackingAppTokenValidator tokenValidator,
        DocumentService documentService,
        CancellationToken cancellationToken)
    {
        var authorizationResult = await AuthorizeAsync(
            httpContext,
            tokenValidator,
            DocumentTrackingPermissions.UpdateDocument,
            cancellationToken);
        if (authorizationResult.Status != DocumentTrackingAuthorizationStatus.Success)
        {
            return ToAuthorizationProblem(authorizationResult);
        }

        var result = await documentService.UpdateAsync(
            id,
            request,
            authorizationResult.Context!,
            cancellationToken);

        return ToDocumentResult(result);
    }

    private static Task<DocumentTrackingAuthorizationResult> AuthorizeAsync(
        HttpContext httpContext,
        DocumentTrackingAppTokenValidator tokenValidator,
        string requiredPermission,
        CancellationToken cancellationToken) =>
        DocumentTrackingAuthorization.RequirePermissionAsync(
            httpContext,
            tokenValidator,
            requiredPermission,
            cancellationToken);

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

    private static IResult ToDocumentResult(DocumentResult result) =>
        result.Status switch
        {
            DocumentResultStatus.Success => Results.Ok(result.Document),
            DocumentResultStatus.NotFound => Results.Problem(
                title: "Document was not found.",
                detail: result.Error,
                statusCode: StatusCodes.Status404NotFound),
            DocumentResultStatus.Conflict => Results.Problem(
                title: "Document state does not allow this action.",
                detail: result.Error,
                statusCode: StatusCodes.Status409Conflict),
            DocumentResultStatus.Invalid => Results.ValidationProblem(result.ValidationErrors!),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
}
