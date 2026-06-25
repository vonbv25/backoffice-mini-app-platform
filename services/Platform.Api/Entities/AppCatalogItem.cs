namespace Platform.Api.Entities;

public sealed class AppCatalogItem : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public required string Slug { get; set; }

    public required string Name { get; set; }

    public required string Description { get; set; }

    public required string Publisher { get; set; }

    public required string Category { get; set; }

    public required string Version { get; set; }

    public required string ManifestUrl { get; set; }

    public required string RemoteEntryUrl { get; set; }

    public required string ModuleScope { get; set; }

    public required string ExposedModule { get; set; }

    public bool IsEnabled { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<AppInstallation> Installations { get; } = new List<AppInstallation>();

    public ICollection<AppPermission> Permissions { get; } = new List<AppPermission>();

    public ICollection<Widget> Widgets { get; } = new List<Widget>();

    public ICollection<AppAllowedOrigin> AllowedOrigins { get; } = new List<AppAllowedOrigin>();

    public ICollection<UserAppPreference> UserPreferences { get; } = new List<UserAppPreference>();
}
