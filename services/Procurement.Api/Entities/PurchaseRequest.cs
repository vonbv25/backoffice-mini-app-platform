namespace Procurement.Api.Entities;

public sealed class PurchaseRequest : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid BusinessUnitId { get; set; }

    public Guid RequesterUserId { get; set; }

    public required string RequestNumber { get; set; }

    public required string Title { get; set; }

    public string? Description { get; set; }

    public string Status { get; set; } = PurchaseRequestStatus.Draft;

    public DateTimeOffset? SubmittedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<PurchaseRequestItem> Items { get; } = new List<PurchaseRequestItem>();

    public ICollection<ProcurementApproval> Approvals { get; } = new List<ProcurementApproval>();
}
