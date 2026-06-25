namespace Platform.Api.Entities;

public sealed class AppPermission : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AppCatalogItemId { get; set; }

    public AppCatalogItem? AppCatalogItem { get; set; }

    public required string AppKey { get; set; }

    public required string PermissionKey { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
