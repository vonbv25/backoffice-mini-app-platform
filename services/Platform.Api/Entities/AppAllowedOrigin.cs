namespace Platform.Api.Entities;

public sealed class AppAllowedOrigin : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AppCatalogItemId { get; set; }

    public AppCatalogItem? AppCatalogItem { get; set; }

    public required string Origin { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
