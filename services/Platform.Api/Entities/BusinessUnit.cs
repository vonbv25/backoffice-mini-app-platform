namespace Platform.Api.Entities;

public sealed class BusinessUnit : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public required string Code { get; set; }

    public required string Name { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<Team> Teams { get; } = new List<Team>();

    public ICollection<AppInstallation> AppInstallations { get; } = new List<AppInstallation>();

    public ICollection<AuditLog> AuditLogs { get; } = new List<AuditLog>();

    public ICollection<Workspace> Workspaces { get; } = new List<Workspace>();

    public ICollection<TenantAdminAssignment> TenantAdminAssignments { get; } = new List<TenantAdminAssignment>();

    public ICollection<TenantWidgetAvailability> WidgetAvailabilities { get; } = new List<TenantWidgetAvailability>();

    public ICollection<TenantBrandingSettings> BrandingSettings { get; } = new List<TenantBrandingSettings>();

    public ICollection<TenantAnnouncement> Announcements { get; } = new List<TenantAnnouncement>();
}
