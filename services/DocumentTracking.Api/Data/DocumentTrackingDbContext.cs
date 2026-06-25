using DocumentTracking.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocumentTracking.Api.Data;

public sealed class DocumentTrackingDbContext(DbContextOptions<DocumentTrackingDbContext> options) : DbContext(options)
{
    public DbSet<DocumentRecord> Documents => Set<DocumentRecord>();

    public override int SaveChanges()
    {
        SetTimestamps();

        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SetTimestamps();

        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DocumentRecord>(entity =>
        {
            entity.ToTable("documents");

            entity.HasKey(document => document.Id).HasName("pk_documents");

            entity.Property(document => document.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(document => document.DocumentNumber)
                .HasColumnName("document_number")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(document => document.Title)
                .HasColumnName("title")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(document => document.Description)
                .HasColumnName("description")
                .HasMaxLength(2000);

            entity.Property(document => document.DocumentType)
                .HasColumnName("document_type")
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(document => document.Status)
                .HasColumnName("status")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(document => document.OwnerUserId)
                .HasColumnName("owner_user_id")
                .IsRequired();

            entity.Property(document => document.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(document => document.ReceivedAt)
                .HasColumnName("received_at")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.Property(document => document.DueAt)
                .HasColumnName("due_at")
                .HasColumnType("timestamp with time zone");

            entity.Property(document => document.ClosedAt)
                .HasColumnName("closed_at")
                .HasColumnType("timestamp with time zone");

            ConfigureTimestamps(entity);

            entity.HasIndex(document => new { document.BusinessUnitId, document.DocumentNumber })
                .IsUnique()
                .HasDatabaseName("ix_documents_business_unit_id_document_number");

            entity.HasIndex(document => document.BusinessUnitId)
                .HasDatabaseName("ix_documents_business_unit_id");

            entity.HasIndex(document => document.OwnerUserId)
                .HasDatabaseName("ix_documents_owner_user_id");

            entity.HasIndex(document => document.Status)
                .HasDatabaseName("ix_documents_status");

            entity.HasIndex(document => document.DocumentType)
                .HasDatabaseName("ix_documents_document_type");
        });
    }

    private static void ConfigureTimestamps<TEntity>(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<TEntity> entity)
        where TEntity : class, IHasTimestamps
    {
        entity.Property(item => item.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        entity.Property(item => item.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();
    }

    private void SetTimestamps()
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var entry in ChangeTracker.Entries<IHasTimestamps>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }

            if (entry.State == EntityState.Modified)
            {
                entry.Property(entity => entity.CreatedAt).IsModified = false;
                entry.Entity.UpdatedAt = now;
            }
        }
    }
}
