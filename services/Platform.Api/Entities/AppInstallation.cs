namespace Platform.Api.Entities;

public sealed class AppInstallation : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AppCatalogItemId { get; set; }

    public AppCatalogItem? AppCatalogItem { get; set; }

    public Guid BusinessUnitId { get; set; }

    public BusinessUnit? BusinessUnit { get; set; }

    public Guid InstalledByUserId { get; set; }

    public User? InstalledByUser { get; set; }

    public required string AppKey { get; set; }

    public required string AppName { get; set; }

    public required string AppVersion { get; set; }

    public required string LaunchUrl { get; set; }

    public required string Status { get; set; }

    public DateTimeOffset InstalledAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<AppVisibilityScope> VisibilityScopes { get; } = new List<AppVisibilityScope>();
}
