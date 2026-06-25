using Microsoft.EntityFrameworkCore;
using Procurement.Api.Entities;

namespace Procurement.Api.Data;

public sealed class ProcurementDbContext(DbContextOptions<ProcurementDbContext> options) : DbContext(options)
{
    public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();

    public DbSet<PurchaseRequestItem> PurchaseRequestItems => Set<PurchaseRequestItem>();

    public DbSet<ProcurementApproval> ProcurementApprovals => Set<ProcurementApproval>();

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
        modelBuilder.Entity<PurchaseRequest>(entity =>
        {
            entity.ToTable("purchase_requests");

            entity.HasKey(request => request.Id).HasName("pk_purchase_requests");

            entity.Property(request => request.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(request => request.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(request => request.RequesterUserId)
                .HasColumnName("requester_user_id")
                .IsRequired();

            entity.Property(request => request.RequestNumber)
                .HasColumnName("request_number")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(request => request.Title)
                .HasColumnName("title")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(request => request.Description)
                .HasColumnName("description")
                .HasMaxLength(2000);

            entity.Property(request => request.Status)
                .HasColumnName("status")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(request => request.SubmittedAt)
                .HasColumnName("submitted_at")
                .HasColumnType("timestamp with time zone");

            ConfigureTimestamps(entity);

            entity.HasIndex(request => new { request.BusinessUnitId, request.RequestNumber })
                .IsUnique()
                .HasDatabaseName("ix_purchase_requests_business_unit_id_request_number");

            entity.HasIndex(request => request.BusinessUnitId)
                .HasDatabaseName("ix_purchase_requests_business_unit_id");

            entity.HasIndex(request => request.RequesterUserId)
                .HasDatabaseName("ix_purchase_requests_requester_user_id");

            entity.HasIndex(request => request.Status)
                .HasDatabaseName("ix_purchase_requests_status");
        });

        modelBuilder.Entity<PurchaseRequestItem>(entity =>
        {
            entity.ToTable("purchase_request_items");

            entity.HasKey(item => item.Id).HasName("pk_purchase_request_items");

            entity.Property(item => item.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(item => item.PurchaseRequestId)
                .HasColumnName("purchase_request_id")
                .IsRequired();

            entity.Property(item => item.Description)
                .HasColumnName("description")
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(item => item.Quantity)
                .HasColumnName("quantity")
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(item => item.UnitPrice)
                .HasColumnName("unit_price")
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(item => item.Currency)
                .HasColumnName("currency")
                .HasMaxLength(3)
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(item => item.PurchaseRequestId)
                .HasDatabaseName("ix_purchase_request_items_purchase_request_id");

            entity.HasOne(item => item.PurchaseRequest)
                .WithMany(request => request.Items)
                .HasForeignKey(item => item.PurchaseRequestId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_purchase_request_items_purchase_requests_purchase_request_id");
        });

        modelBuilder.Entity<ProcurementApproval>(entity =>
        {
            entity.ToTable("procurement_approvals");

            entity.HasKey(approval => approval.Id).HasName("pk_procurement_approvals");

            entity.Property(approval => approval.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(approval => approval.PurchaseRequestId)
                .HasColumnName("purchase_request_id")
                .IsRequired();

            entity.Property(approval => approval.ApproverUserId)
                .HasColumnName("approver_user_id")
                .IsRequired();

            entity.Property(approval => approval.Decision)
                .HasColumnName("decision")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(approval => approval.Comments)
                .HasColumnName("comments")
                .HasMaxLength(2000);

            entity.Property(approval => approval.DecidedAt)
                .HasColumnName("decided_at")
                .HasColumnType("timestamp with time zone");

            ConfigureTimestamps(entity);

            entity.HasIndex(approval => approval.PurchaseRequestId)
                .HasDatabaseName("ix_procurement_approvals_purchase_request_id");

            entity.HasIndex(approval => approval.ApproverUserId)
                .HasDatabaseName("ix_procurement_approvals_approver_user_id");

            entity.HasOne(approval => approval.PurchaseRequest)
                .WithMany(request => request.Approvals)
                .HasForeignKey(approval => approval.PurchaseRequestId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_procurement_approvals_purchase_requests_purchase_request_id");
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
