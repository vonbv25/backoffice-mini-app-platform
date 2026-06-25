using System.Text.Json;
using Platform.Api.AppManifests;
using Procurement.Api.Manifests;

namespace Platform.Api.Tests.AppManifests;

public sealed class ProcurementMiniAppManifestTests
{
    [Fact]
    public void Procurement_manifest_is_accepted_by_platform_validator()
    {
        var manifestJson = JsonSerializer.Serialize(
            ProcurementMiniAppManifest.Create(),
            JsonSerializerOptions.Web);
        var platformManifest = JsonSerializer.Deserialize<AppManifestDto>(
            manifestJson,
            JsonSerializerOptions.Web);

        var result = new AppManifestValidator().Validate(platformManifest);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }
}
