namespace Platform.Api.Entities;

public sealed class AttachmentReference : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EvidenceItemId { get; set; }

    public EvidenceItem? EvidenceItem { get; set; }

    public required string FileName { get; set; }

    public required string ContentType { get; set; }

    public required string StorageProvider { get; set; }

    public required string StorageKey { get; set; }

    public long SizeBytes { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
