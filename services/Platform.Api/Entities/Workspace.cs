namespace Platform.Api.Entities;

public sealed class Workspace : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OwnerUserId { get; set; }

    public User? OwnerUser { get; set; }

    public Guid BusinessUnitId { get; set; }

    public BusinessUnit? BusinessUnit { get; set; }

    public required string Name { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<WorkspaceWidget> Widgets { get; } = new List<WorkspaceWidget>();

    public ICollection<WorkspaceShare> Shares { get; } = new List<WorkspaceShare>();
}
