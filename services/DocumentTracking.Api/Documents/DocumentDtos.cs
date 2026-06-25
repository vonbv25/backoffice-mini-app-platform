namespace DocumentTracking.Api.Documents;

public sealed record CreateDocumentRequest(
    string? Title,
    string? Description,
    string? DocumentType,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset? DueAt);

public sealed record UpdateDocumentRequest(
    string? Title,
    string? Description,
    string? DocumentType,
    string? Status,
    DateTimeOffset? DueAt);

public sealed record DocumentResponse(
    Guid Id,
    string DocumentNumber,
    string Title,
    string? Description,
    string DocumentType,
    string Status,
    Guid OwnerUserId,
    Guid BusinessUnitId,
    DateTimeOffset ReceivedAt,
    DateTimeOffset? DueAt,
    DateTimeOffset? ClosedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
