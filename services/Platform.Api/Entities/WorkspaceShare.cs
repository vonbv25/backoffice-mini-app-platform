namespace Platform.Api.Entities;

public sealed class WorkspaceShare : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid WorkspaceId { get; set; }

    public Workspace? Workspace { get; set; }

    public required string TargetType { get; set; }

    public Guid TargetId { get; set; }

    public required string AccessLevel { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
