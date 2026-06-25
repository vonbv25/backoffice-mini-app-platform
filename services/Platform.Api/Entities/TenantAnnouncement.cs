namespace Platform.Api.Entities;

public sealed class TenantAnnouncement : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid BusinessUnitId { get; set; }

    public BusinessUnit? BusinessUnit { get; set; }

    public required string Title { get; set; }

    public required string Message { get; set; }

    public required string Tone { get; set; }

    public bool IsEnabled { get; set; }

    public DateTimeOffset? StartsAt { get; set; }

    public DateTimeOffset? EndsAt { get; set; }

    public bool IsDismissible { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
