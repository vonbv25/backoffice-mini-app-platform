namespace Platform.Api.Entities;

public sealed class AppVisibilityScope : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AppInstallationId { get; set; }

    public AppInstallation? AppInstallation { get; set; }

    public required string ScopeType { get; set; }

    public Guid ScopeId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
