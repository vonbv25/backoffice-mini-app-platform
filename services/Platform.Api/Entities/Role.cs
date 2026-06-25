namespace Platform.Api.Entities;

public sealed class Role : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public required string Name { get; set; }

    public required string Description { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<UserRole> UserRoles { get; } = new List<UserRole>();
}
