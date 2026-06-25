namespace Platform.Api.Entities;

public sealed class Widget : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AppCatalogItemId { get; set; }

    public AppCatalogItem? AppCatalogItem { get; set; }

    public required string WidgetKey { get; set; }

    public required string Name { get; set; }

    public required string Description { get; set; }

    public required string RemoteEntryUrl { get; set; }

    public required string ModuleScope { get; set; }

    public required string ExposedModule { get; set; }

    public int DefaultWidth { get; set; }

    public int DefaultHeight { get; set; }

    public required string ConfigSchema { get; set; }

    public required string RequiredPermission { get; set; }

    public required string Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<WidgetAppDependency> Dependencies { get; } = new List<WidgetAppDependency>();

    public ICollection<TenantWidgetAvailability> TenantAvailabilities { get; } = new List<TenantWidgetAvailability>();
}
