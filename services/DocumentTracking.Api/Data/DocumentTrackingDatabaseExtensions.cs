using DocumentTracking.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace DocumentTracking.Api.Data;

public static class DocumentTrackingDatabaseExtensions
{
    private static readonly Guid AdminUserId = Guid.Parse("01000000-0000-0000-0000-000000000001");
    private static readonly Guid RegularUserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");

    public static async Task MigrateDocumentTrackingDatabaseAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() && !app.Environment.IsPoc())
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DocumentTrackingDbContext>();
        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("DocumentTrackingDatabase");

        if (dbContext.Database.IsSqlite())
        {
            await dbContext.Database.EnsureCreatedAsync();
        }
        else if (dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync();
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync();
        }

        await SeedDevelopmentDataAsync(dbContext);

        logger.LogInformation("Document Tracking database schema and seed data are up to date.");
    }

    private static async Task SeedDevelopmentDataAsync(DocumentTrackingDbContext dbContext)
    {
        if (await dbContext.Documents.AnyAsync())
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        dbContext.Documents.AddRange(
            CreateSeedDocument("DOC-20260501-0001", "Vendor onboarding packet", "Vendor", DocumentStatus.Received, AdminUserId, now.AddDays(-2), now.AddDays(5)),
            CreateSeedDocument("DOC-20260502-0002", "Facilities policy refresh", "Policy", DocumentStatus.InReview, RegularUserId, now.AddDays(-9), now.AddDays(2)),
            CreateSeedDocument("DOC-20260503-0003", "Supplier insurance certificate", "Certificate", DocumentStatus.Approved, AdminUserId, now.AddDays(-15), now.AddDays(-1), now.AddDays(-1)),
            CreateSeedDocument("DOC-20260504-0004", "Legacy storage schedule", "Record", DocumentStatus.Archived, RegularUserId, now.AddDays(-32), now.AddDays(-12), now.AddDays(-10)),
            CreateSeedDocument("DOC-20260505-0005", "Rejected invoice correction", "Invoice", DocumentStatus.Rejected, AdminUserId, now.AddDays(-6), now.AddDays(1), now.AddDays(-1)));

        await dbContext.SaveChangesAsync();
    }

    private static DocumentRecord CreateSeedDocument(
        string documentNumber,
        string title,
        string documentType,
        string status,
        Guid ownerUserId,
        DateTimeOffset receivedAt,
        DateTimeOffset? dueAt,
        DateTimeOffset? closedAt = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            DocumentNumber = documentNumber,
            Title = title,
            Description = $"Seeded local development {documentType.ToLowerInvariant()} document.",
            DocumentType = documentType,
            Status = status,
            OwnerUserId = ownerUserId,
            BusinessUnitId = BusinessUnitId,
            ReceivedAt = receivedAt,
            DueAt = dueAt,
            ClosedAt = closedAt
        };

    private static bool IsPoc(this IHostEnvironment environment) =>
        string.Equals(environment.EnvironmentName, "Poc", StringComparison.OrdinalIgnoreCase);

    private static bool IsSqlite(this DatabaseFacade database) =>
        string.Equals(database.ProviderName, "Microsoft.EntityFrameworkCore.Sqlite", StringComparison.Ordinal);
}
