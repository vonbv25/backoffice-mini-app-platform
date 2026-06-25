namespace Platform.Api.Entities;

public sealed class WidgetAppDependency : IHasTimestamps
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid WidgetId { get; set; }

    public Widget? Widget { get; set; }

    public required string RequiredAppKey { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
