using DocumentTracking.Api.Authentication;
using DocumentTracking.Api.Data;
using DocumentTracking.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocumentTracking.Api.Documents;

public sealed class DocumentService(DocumentTrackingDbContext dbContext)
{
    public async Task<IReadOnlyCollection<DocumentResponse>> ListAsync(
        DocumentTrackingAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Documents
            .AsNoTracking()
            .Where(document => document.BusinessUnitId == context.BusinessUnitId);
        var documents = dbContext.Database.IsSqlite()
            ? (await query.ToListAsync(cancellationToken))
                .OrderByDescending(document => document.UpdatedAt)
                .ThenByDescending(document => document.Id)
                .ToArray()
            : await query
                .OrderByDescending(document => document.UpdatedAt)
                .ThenByDescending(document => document.Id)
                .ToArrayAsync(cancellationToken);

        return documents.Select(ToResponse).ToArray();
    }

    public async Task<DocumentResult> CreateAsync(
        CreateDocumentRequest request,
        DocumentTrackingAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var errors = DocumentValidator.ValidateCreate(request);
        if (errors.Count > 0)
        {
            return DocumentResult.Invalid(errors);
        }

        var id = Guid.NewGuid();
        var receivedAt = request.ReceivedAt ?? DateTimeOffset.UtcNow;
        var document = new DocumentRecord
        {
            Id = id,
            DocumentNumber = CreateDocumentNumber(id),
            Title = request.Title!.Trim(),
            Description = NormalizeOptionalText(request.Description),
            DocumentType = request.DocumentType!.Trim(),
            Status = DocumentStatus.Received,
            OwnerUserId = context.UserId,
            BusinessUnitId = context.BusinessUnitId,
            ReceivedAt = receivedAt,
            DueAt = request.DueAt
        };

        dbContext.Documents.Add(document);
        await dbContext.SaveChangesAsync(cancellationToken);

        return DocumentResult.Success(ToResponse(document));
    }

    public async Task<DocumentResult> UpdateAsync(
        Guid id,
        UpdateDocumentRequest? request,
        DocumentTrackingAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var errors = DocumentValidator.ValidateUpdate(request);
        if (errors.Count > 0)
        {
            return DocumentResult.Invalid(errors);
        }

        var document = await dbContext.Documents.SingleOrDefaultAsync(
            item => item.Id == id && item.BusinessUnitId == context.BusinessUnitId,
            cancellationToken);
        if (document is null)
        {
            return DocumentResult.NotFound(id);
        }

        if (request!.Title is not null)
        {
            document.Title = request.Title.Trim();
        }

        if (request.Description is not null)
        {
            document.Description = NormalizeOptionalText(request.Description);
        }

        if (request.DocumentType is not null)
        {
            document.DocumentType = request.DocumentType.Trim();
        }

        if (request.DueAt is not null)
        {
            document.DueAt = request.DueAt;
        }

        if (!string.IsNullOrWhiteSpace(request.Status) && !string.Equals(document.Status, request.Status, StringComparison.Ordinal))
        {
            document.Status = request.Status;
            document.ClosedAt = request.Status is DocumentStatus.Approved or DocumentStatus.Rejected or DocumentStatus.Archived
                ? DateTimeOffset.UtcNow
                : null;
        }

        if (document.DueAt is not null && document.DueAt < document.ReceivedAt)
        {
            return DocumentResult.Conflict("Due date must be later than or equal to received date.");
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return DocumentResult.Success(ToResponse(document));
    }

    private static string CreateDocumentNumber(Guid id) =>
        $"DOC-{DateTimeOffset.UtcNow:yyyyMMdd}-{id.ToString("N")[..8].ToUpperInvariant()}";

    private static string? NormalizeOptionalText(string? value)
    {
        var trimmed = value?.Trim();

        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }

    private static DocumentResponse ToResponse(DocumentRecord document) =>
        new(
            document.Id,
            document.DocumentNumber,
            document.Title,
            document.Description,
            document.DocumentType,
            document.Status,
            document.OwnerUserId,
            document.BusinessUnitId,
            document.ReceivedAt,
            document.DueAt,
            document.ClosedAt,
            document.CreatedAt,
            document.UpdatedAt);
}
