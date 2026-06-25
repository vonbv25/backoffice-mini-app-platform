namespace DocumentTracking.Api.Entities;

public static class DocumentStatus
{
    public const string Received = "received";
    public const string InReview = "in_review";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public const string Archived = "archived";

    public static readonly IReadOnlyCollection<string> All =
    [
        Received,
        InReview,
        Approved,
        Rejected,
        Archived
    ];

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status)
        && All.Contains(status, StringComparer.Ordinal);
}
