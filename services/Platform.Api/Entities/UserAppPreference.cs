namespace Platform.Api.Entities;

public sealed class UserAppPreference : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public User? User { get; set; }

    public Guid AppCatalogItemId { get; set; }

    public AppCatalogItem? AppCatalogItem { get; set; }

    public required string Status { get; set; }

    public bool IsShortcut { get; set; }

    public int? ShortcutSortOrder { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
