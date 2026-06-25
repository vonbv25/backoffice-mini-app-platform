namespace Platform.Api.Entities;

public sealed class AuditLog : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public required string EventType { get; set; }

    public Guid? ActorUserId { get; set; }

    public User? ActorUser { get; set; }

    public Guid? BusinessUnitId { get; set; }

    public BusinessUnit? BusinessUnit { get; set; }

    public Guid? AppCatalogItemId { get; set; }

    public AppCatalogItem? AppCatalogItem { get; set; }

    public Guid? AppInstallationId { get; set; }

    public AppInstallation? AppInstallation { get; set; }

    public required string DetailsJson { get; set; }

    public DateTimeOffset OccurredAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
