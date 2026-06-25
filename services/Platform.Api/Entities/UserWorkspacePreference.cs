namespace Platform.Api.Entities;

public sealed class UserWorkspacePreference : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public User? User { get; set; }

    public Guid? HomeWorkspaceId { get; set; }

    public Workspace? HomeWorkspace { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
