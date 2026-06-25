namespace Platform.Api.Entities;

public sealed class OperationalComment : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid BusinessUnitId { get; set; }

    public BusinessUnit? BusinessUnit { get; set; }

    public required string SubjectType { get; set; }

    public required string SubjectId { get; set; }

    public required string Body { get; set; }

    public Guid? AuthorUserId { get; set; }

    public User? AuthorUser { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
