using DocumentTracking.Api.Authentication;
using DocumentTracking.Api.Data;
using DocumentTracking.Api.Documents;
using DocumentTracking.Api.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DocumentTracking.Api.Tests.Documents;

public sealed class DocumentServiceTests
{
    private static readonly Guid UserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000002");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherBusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000099");

    [Fact]
    public async Task Create_uses_token_user_and_business_unit_claims()
    {
        await using var dbContext = CreateDbContext();
        var service = new DocumentService(dbContext);

        var result = await service.CreateAsync(
            new CreateDocumentRequest(
                "Vendor onboarding packet",
                "Ready for finance review.",
                "Contract",
                ReceivedAt: DateTimeOffset.UtcNow.AddDays(-1),
                DueAt: DateTimeOffset.UtcNow.AddDays(5)),
            CreateContext(),
            CancellationToken.None);

        Assert.Equal(DocumentResultStatus.Success, result.Status);
        Assert.NotNull(result.Document);
        Assert.Equal(UserId, result.Document.OwnerUserId);
        Assert.Equal(BusinessUnitId, result.Document.BusinessUnitId);
        Assert.Equal(DocumentStatus.Received, result.Document.Status);
        Assert.StartsWith("DOC-", result.Document.DocumentNumber, StringComparison.Ordinal);

        var stored = await dbContext.Documents.SingleAsync();
        Assert.Equal(UserId, stored.OwnerUserId);
        Assert.Equal(BusinessUnitId, stored.BusinessUnitId);
    }

    [Fact]
    public async Task Update_changes_status_and_sets_closed_at_for_terminal_status()
    {
        await using var dbContext = CreateDbContext();
        var document = SeedDocument(dbContext, "DOC-1", BusinessUnitId, DocumentStatus.InReview);
        await dbContext.SaveChangesAsync();
        var service = new DocumentService(dbContext);

        var result = await service.UpdateAsync(
            document.Id,
            new UpdateDocumentRequest(
                Title: null,
                Description: null,
                DocumentType: null,
                Status: DocumentStatus.Approved,
                DueAt: null),
            CreateContext(),
            CancellationToken.None);

        Assert.Equal(DocumentResultStatus.Success, result.Status);
        Assert.Equal(DocumentStatus.Approved, result.Document!.Status);
        Assert.NotNull(result.Document.ClosedAt);
    }

    [Fact]
    public async Task Reads_are_scoped_to_token_business_unit()
    {
        await using var dbContext = CreateDbContext();
        SeedDocument(dbContext, "DOC-1", BusinessUnitId, DocumentStatus.Received);
        var otherDocument = SeedDocument(dbContext, "DOC-OTHER", OtherBusinessUnitId, DocumentStatus.Received);
        await dbContext.SaveChangesAsync();
        var service = new DocumentService(dbContext);

        var list = await service.ListAsync(CreateContext(), CancellationToken.None);
        var lookup = await service.UpdateAsync(
            otherDocument.Id,
            new UpdateDocumentRequest(null, null, null, DocumentStatus.Approved, null),
            CreateContext(),
            CancellationToken.None);

        Assert.Single(list);
        Assert.Equal("DOC-1", list.Single().DocumentNumber);
        Assert.Equal(DocumentResultStatus.NotFound, lookup.Status);
    }

    [Fact]
    public async Task Sqlite_list_orders_documents_without_provider_translation_error()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var dbContext = CreateSqliteDbContext(connection);
        await dbContext.Database.EnsureCreatedAsync();
        SeedDocument(dbContext, "DOC-1", BusinessUnitId, DocumentStatus.Received);
        await dbContext.SaveChangesAsync();
        var service = new DocumentService(dbContext);

        var list = await service.ListAsync(CreateContext(), CancellationToken.None);

        Assert.Equal("DOC-1", Assert.Single(list).DocumentNumber);
    }

    [Fact]
    public async Task Update_rejects_invalid_status()
    {
        await using var dbContext = CreateDbContext();
        var document = SeedDocument(dbContext, "DOC-1", BusinessUnitId, DocumentStatus.Received);
        await dbContext.SaveChangesAsync();
        var service = new DocumentService(dbContext);

        var result = await service.UpdateAsync(
            document.Id,
            new UpdateDocumentRequest(null, null, null, "parked", null),
            CreateContext(),
            CancellationToken.None);

        Assert.Equal(DocumentResultStatus.Invalid, result.Status);
        Assert.Contains("Status", result.ValidationErrors!.Keys);
    }

    private static DocumentTrackingDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<DocumentTrackingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static DocumentTrackingDbContext CreateSqliteDbContext(SqliteConnection connection) =>
        new(new DbContextOptionsBuilder<DocumentTrackingDbContext>()
            .UseSqlite(connection)
            .Options);

    private static DocumentTrackingAppTokenContext CreateContext() =>
        new(
            UserId,
            AppId,
            "document-tracking",
            BusinessUnitId,
            TeamIds: [],
            Permissions:
            [
                "document_tracking.view",
                "document_tracking.create_document",
                "document_tracking.update_document"
            ]);

    private static DocumentRecord SeedDocument(
        DocumentTrackingDbContext dbContext,
        string documentNumber,
        Guid businessUnitId,
        string status)
    {
        var document = new DocumentRecord
        {
            Id = Guid.NewGuid(),
            DocumentNumber = documentNumber,
            Title = documentNumber,
            DocumentType = "Policy",
            Status = status,
            OwnerUserId = UserId,
            BusinessUnitId = businessUnitId,
            ReceivedAt = DateTimeOffset.UtcNow.AddDays(-3)
        };

        dbContext.Documents.Add(document);
        return document;
    }
}
