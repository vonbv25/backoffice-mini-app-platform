using System.Text.Json;
using DocumentTracking.Api.Manifests;
using Platform.Api.AppManifests;

namespace Platform.Api.Tests.AppManifests;

public sealed class DocumentTrackingMiniAppManifestTests
{
    [Fact]
    public void Document_tracking_manifest_is_accepted_by_platform_validator()
    {
        var manifestJson = JsonSerializer.Serialize(
            DocumentTrackingMiniAppManifest.Create(),
            JsonSerializerOptions.Web);
        var platformManifest = JsonSerializer.Deserialize<AppManifestDto>(
            manifestJson,
            JsonSerializerOptions.Web);

        var result = new AppManifestValidator().Validate(platformManifest);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }
}
