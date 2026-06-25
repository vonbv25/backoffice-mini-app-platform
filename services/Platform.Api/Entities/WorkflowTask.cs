namespace Platform.Api.Entities;

public sealed class WorkflowTask : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid WorkflowInstanceId { get; set; }

    public WorkflowInstance? WorkflowInstance { get; set; }

    public Guid? AssignedToUserId { get; set; }

    public User? AssignedToUser { get; set; }

    public Guid? AssignedToTeamId { get; set; }

    public Team? AssignedToTeam { get; set; }

    public required string Title { get; set; }

    public required string Status { get; set; }

    public string? RequiredRole { get; set; }

    public DateTimeOffset? DueAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<ApprovalDecision> Decisions { get; } = new List<ApprovalDecision>();
}
