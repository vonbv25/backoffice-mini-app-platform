namespace Platform.Api.Authentication;

public interface ICurrentUserContextResolver
{
    Task<CurrentUserContextResolution> ResolveAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken);
}
