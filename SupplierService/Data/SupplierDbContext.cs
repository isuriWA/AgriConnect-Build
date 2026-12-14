using Microsoft.EntityFrameworkCore;
using SupplierService.Entities;

namespace SupplierService.Data;

public class SupplierDbContext : DbContext
{
    public SupplierDbContext(DbContextOptions<SupplierDbContext> options) : base(options)
    {
    }

    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SupplierRegion> SupplierRegions => Set<SupplierRegion>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<SupplyRequest> SupplyRequests => Set<SupplyRequest>();
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<SupplierOrder> Orders => Set<SupplierOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Supplier>(e =>
        {
            e.Property(s => s.CompanyName).IsRequired().HasMaxLength(150);
            e.Property(s => s.ContactName).IsRequired().HasMaxLength(100);
            e.Property(s => s.Email).IsRequired().HasMaxLength(150);
            e.Property(s => s.Phone).IsRequired().HasMaxLength(20);
            e.Property(s => s.Address).IsRequired().HasMaxLength(300);
            e.Property(s => s.PasswordHash).IsRequired().HasMaxLength(500);

            e.HasIndex(s => s.Email).IsUnique();
        });

        modelBuilder.Entity<SupplierRegion>(e =>
        {
            e.Property(r => r.District).IsRequired().HasMaxLength(100);
            e.HasIndex(r => new { r.SupplierId, r.District }).IsUnique();
            e.HasIndex(r => r.District);

            e.HasOne(r => r.Supplier)
                .WithMany(s => s.Regions)
                .HasForeignKey(r => r.SupplierId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InventoryItem>(e =>
        {
            e.Property(i => i.Name).IsRequired().HasMaxLength(150);
            e.Property(i => i.Category).IsRequired().HasMaxLength(100);
            e.Property(i => i.Unit).IsRequired().HasMaxLength(20);
            e.Property(i => i.QuantityInStock).HasColumnType("decimal(18,2)");
            e.Property(i => i.UnitPrice).HasColumnType("decimal(18,2)");
            e.Property(i => i.ReorderLevel).HasColumnType("decimal(18,2)");

            e.HasIndex(i => new { i.SupplierId, i.Name });

            e.HasOne(i => i.Supplier)
                .WithMany(s => s.InventoryItems)
                .HasForeignKey(i => i.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockMovement>(e =>
        {
            e.Property(m => m.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(m => m.QuantityChange).HasColumnType("decimal(18,2)");
            e.Property(m => m.BalanceAfter).HasColumnType("decimal(18,2)");
            e.Property(m => m.Reason).HasMaxLength(500);

            e.HasOne(m => m.InventoryItem)
                .WithMany(i => i.Movements)
                .HasForeignKey(m => m.InventoryItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SupplyRequest>(e =>
        {
            e.Property(r => r.ReferenceNumber).IsRequired().HasMaxLength(30);
            e.Property(r => r.FarmerName).IsRequired().HasMaxLength(150);
            e.Property(r => r.Region).IsRequired().HasMaxLength(100);
            e.Property(r => r.ItemName).IsRequired().HasMaxLength(200);
            e.Property(r => r.Quantity).HasColumnType("decimal(18,2)");
            e.Property(r => r.Unit).IsRequired().HasMaxLength(20);
            e.Property(r => r.DeliveryLocation).IsRequired().HasMaxLength(300);
            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);

            e.HasIndex(r => r.SourceRequestId).IsUnique();
            e.HasIndex(r => new { r.Region, r.Status });
        });

        modelBuilder.Entity<Quotation>(e =>
        {
            e.Property(q => q.UnitPrice).HasColumnType("decimal(18,2)");
            e.Property(q => q.QuantityOffered).HasColumnType("decimal(18,2)");
            e.Property(q => q.Notes).HasMaxLength(1000);
            e.Property(q => q.LastSyncError).HasMaxLength(500);
            e.Property(q => q.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(q => q.OfficerSyncStatus).HasConversion<string>().HasMaxLength(20);

            e.HasIndex(q => new { q.SupplyRequestId, q.SupplierId });

            e.HasOne(q => q.SupplyRequest)
                .WithMany(r => r.Quotations)
                .HasForeignKey(q => q.SupplyRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(q => q.Supplier)
                .WithMany(s => s.Quotations)
                .HasForeignKey(q => q.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(q => q.InventoryItem)
                .WithMany()
                .HasForeignKey(q => q.InventoryItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SupplierOrder>(e =>
        {
            e.ToTable("Orders");
            e.Property(o => o.FarmerName).IsRequired().HasMaxLength(150);
            e.Property(o => o.ItemName).IsRequired().HasMaxLength(200);
            e.Property(o => o.Quantity).HasColumnType("decimal(18,2)");
            e.Property(o => o.UnitPrice).HasColumnType("decimal(18,2)");
            e.Property(o => o.TotalPrice).HasColumnType("decimal(18,2)");
            e.Property(o => o.DeliveryLocation).IsRequired().HasMaxLength(300);
            e.Property(o => o.StatusNote).HasMaxLength(500);
            e.Property(o => o.LastSyncError).HasMaxLength(500);
            e.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(o => o.FarmerSyncStatus).HasConversion<string>().HasMaxLength(20);

            e.HasIndex(o => o.SourceOrderId).IsUnique();
            e.HasIndex(o => new { o.SupplierId, o.Status });

            e.HasOne(o => o.SupplyRequest).WithMany().HasForeignKey(o => o.SupplyRequestId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.Quotation).WithMany().HasForeignKey(o => o.QuotationId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.Supplier).WithMany(s => s.Orders).HasForeignKey(o => o.SupplierId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.InventoryItem).WithMany().HasForeignKey(o => o.InventoryItemId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
