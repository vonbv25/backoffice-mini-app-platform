namespace DocumentTracking.Api.Entities;

public sealed class DocumentRecord : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public required string DocumentNumber { get; set; }

    public required string Title { get; set; }

    public string? Description { get; set; }

    public required string DocumentType { get; set; }

    public string Status { get; set; } = DocumentStatus.Received;

    public Guid OwnerUserId { get; set; }

    public Guid BusinessUnitId { get; set; }

    public DateTimeOffset ReceivedAt { get; set; }

    public DateTimeOffset? DueAt { get; set; }

    public DateTimeOffset? ClosedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
