namespace Procurement.Api.Entities;

public sealed class ProcurementApproval : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PurchaseRequestId { get; set; }

    public PurchaseRequest? PurchaseRequest { get; set; }

    public Guid ApproverUserId { get; set; }

    public string Decision { get; set; } = ProcurementApprovalDecision.Pending;

    public string? Comments { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
