namespace DocumentTracking.Api.Widgets;

public sealed record DocumentStatusWidgetDataResponse(
    int Total,
    IReadOnlyCollection<ChartSegmentResponse> Segments);

public sealed record ChartSegmentResponse(
    string Key,
    string Label,
    int Count);

public sealed record DocumentAgingWidgetDataResponse(
    IReadOnlyCollection<ChartPointResponse> Points);

public sealed record ChartPointResponse(
    string Label,
    decimal Value);
