namespace Platform.Api.Entities;

public sealed class OrganizationUnit : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid BusinessUnitId { get; set; }

    public BusinessUnit? BusinessUnit { get; set; }

    public Guid? ParentOrganizationUnitId { get; set; }

    public OrganizationUnit? ParentOrganizationUnit { get; set; }

    public required string Code { get; set; }

    public required string Name { get; set; }

    public required string Type { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<OrganizationUnit> Children { get; } = new List<OrganizationUnit>();
}
