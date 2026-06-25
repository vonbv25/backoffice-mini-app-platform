namespace Platform.Api.Entities;

public sealed class ApprovalDecision : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid WorkflowTaskId { get; set; }

    public WorkflowTask? WorkflowTask { get; set; }

    public Guid DecidedByUserId { get; set; }

    public User? DecidedByUser { get; set; }

    public required string Decision { get; set; }

    public string? Comment { get; set; }

    public DateTimeOffset DecidedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
