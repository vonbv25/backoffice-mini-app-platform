namespace Platform.Api.Entities;

public sealed class EvidenceItem : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid BusinessUnitId { get; set; }

    public BusinessUnit? BusinessUnit { get; set; }

    public required string SourceModuleKey { get; set; }

    public required string SubjectType { get; set; }

    public required string SubjectId { get; set; }

    public required string EvidenceType { get; set; }

    public required string Title { get; set; }

    public required string Description { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public User? CreatedByUser { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<AttachmentReference> Attachments { get; } = new List<AttachmentReference>();
}
