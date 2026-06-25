namespace Platform.Api.Entities;

public sealed class User : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public required string Email { get; set; }

    public required string DisplayName { get; set; }

    public bool IsAdmin { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<TeamMember> TeamMemberships { get; } = new List<TeamMember>();

    public ICollection<UserRole> UserRoles { get; } = new List<UserRole>();

    public ICollection<AppInstallation> InstalledApps { get; } = new List<AppInstallation>();

    public ICollection<AuditLog> AuditLogs { get; } = new List<AuditLog>();

    public ICollection<UserAppPreference> AppPreferences { get; } = new List<UserAppPreference>();

    public ICollection<Workspace> Workspaces { get; } = new List<Workspace>();

    public ICollection<UserWorkspacePreference> WorkspacePreferences { get; } = new List<UserWorkspacePreference>();

    public ICollection<TenantAdminAssignment> TenantAdminAssignments { get; } = new List<TenantAdminAssignment>();
}
