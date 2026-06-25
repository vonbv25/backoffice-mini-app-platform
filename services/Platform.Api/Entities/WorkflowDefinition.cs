namespace Platform.Api.Entities;

public sealed class WorkflowDefinition : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid BusinessUnitId { get; set; }

    public BusinessUnit? BusinessUnit { get; set; }

    public required string WorkflowKey { get; set; }

    public required string Name { get; set; }

    public required string Description { get; set; }

    public string? ModuleKey { get; set; }

    public bool IsEnabled { get; set; } = true;

    public required string DefinitionJson { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<WorkflowInstance> Instances { get; } = new List<WorkflowInstance>();
}
