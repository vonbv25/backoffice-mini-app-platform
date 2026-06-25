using System.Net.Http.Json;
using System.Text.Json;
using Platform.Api.Entities;

namespace Platform.Api.AppManifests;

public sealed class HttpAppManifestLoader(HttpClient httpClient) : IAppManifestLoader
{
    public async Task<AppManifestLoadResult> LoadAsync(
        AppCatalogItem app,
        CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(app.ManifestUrl, UriKind.Absolute, out var manifestUri)
            || !IsHttpUrl(manifestUri))
        {
            return AppManifestLoadResult.Failure("App catalog item does not have a valid HTTP manifest URL.");
        }

        try
        {
            using var response = await httpClient.GetAsync(manifestUri, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return AppManifestLoadResult.Failure(
                    $"Manifest fetch returned HTTP {(int)response.StatusCode}.");
            }

            var manifest = await response.Content.ReadFromJsonAsync<AppManifestDto>(
                JsonSerializerOptions.Web,
                cancellationToken);

            return manifest is null
                ? AppManifestLoadResult.Failure("Manifest response body was empty.")
                : AppManifestLoadResult.Success(manifest);
        }
        catch (HttpRequestException exception)
        {
            return AppManifestLoadResult.Failure($"Manifest fetch failed: {exception.Message}");
        }
        catch (JsonException exception)
        {
            return AppManifestLoadResult.Failure($"Manifest JSON is invalid: {exception.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AppManifestLoadResult.Failure("Manifest fetch timed out.");
        }
    }

    private static bool IsHttpUrl(Uri uri) =>
        (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        && string.IsNullOrEmpty(uri.UserInfo);
}
