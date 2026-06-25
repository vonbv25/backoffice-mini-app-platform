namespace Platform.Api.Entities;

public sealed class WorkflowInstance : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid WorkflowDefinitionId { get; set; }

    public WorkflowDefinition? WorkflowDefinition { get; set; }

    public Guid BusinessUnitId { get; set; }

    public BusinessUnit? BusinessUnit { get; set; }

    public required string SubjectType { get; set; }

    public required string SubjectId { get; set; }

    public required string Title { get; set; }

    public required string Status { get; set; }

    public Guid? StartedByUserId { get; set; }

    public User? StartedByUser { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<WorkflowTask> Tasks { get; } = new List<WorkflowTask>();
}
