namespace Platform.Api.Entities;

public sealed class TenantBrandingSettings : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid BusinessUnitId { get; set; }

    public BusinessUnit? BusinessUnit { get; set; }

    public string? DisplayNameOverride { get; set; }

    public string? LogoUrl { get; set; }

    public string? BackgroundImageUrl { get; set; }

    public string? BackgroundColor { get; set; }

    public string? PrimaryColor { get; set; }

    public string? AccentColor { get; set; }

    public string? SurfaceColor { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
