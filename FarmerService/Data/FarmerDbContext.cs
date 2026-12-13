using FarmerService.Entities;
using Microsoft.EntityFrameworkCore;

namespace FarmerService.Data;

public class FarmerDbContext : DbContext
{
    public FarmerDbContext(DbContextOptions<FarmerDbContext> options) : base(options)
    {
    }

    public DbSet<Farmer> Farmers => Set<Farmer>();
    public DbSet<SupplyRequest> SupplyRequests => Set<SupplyRequest>();
    public DbSet<ApprovedQuotation> ApprovedQuotations => Set<ApprovedQuotation>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<CropListing> CropListings => Set<CropListing>();
    public DbSet<BuyerInquiry> BuyerInquiries => Set<BuyerInquiry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Farmer>(e =>
        {
            e.Property(f => f.FullName).IsRequired().HasMaxLength(100);
            e.Property(f => f.Nic).IsRequired().HasMaxLength(20);
            e.Property(f => f.Email).IsRequired().HasMaxLength(150);
            e.Property(f => f.Phone).IsRequired().HasMaxLength(20);
            e.Property(f => f.Region).IsRequired().HasMaxLength(100);
            e.Property(f => f.Address).IsRequired().HasMaxLength(300);
            e.Property(f => f.FarmSizeAcres).HasColumnType("decimal(18,2)");
            e.Property(f => f.MainCrops).HasMaxLength(300);
            e.Property(f => f.PasswordHash).IsRequired().HasMaxLength(500);

            e.HasIndex(f => f.Email).IsUnique();
            e.HasIndex(f => f.Nic).IsUnique();
            e.HasIndex(f => f.Region);
        });

        modelBuilder.Entity<SupplyRequest>(e =>
        {
            e.Property(r => r.ReferenceNumber).IsRequired().HasMaxLength(30);
            e.Property(r => r.ItemName).IsRequired().HasMaxLength(200);
            e.Property(r => r.Quantity).HasColumnType("decimal(18,2)");
            e.Property(r => r.DeliveryLocation).IsRequired().HasMaxLength(300);
            e.Property(r => r.Region).IsRequired().HasMaxLength(100);
            e.Property(r => r.Notes).HasMaxLength(1000);

            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(r => r.OfficerSyncStatus).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.SupplierNotifyStatus).HasConversion<string>().HasMaxLength(20);

            e.Property(r => r.LastOfficerSyncError).HasMaxLength(500);
            e.Property(r => r.LastSupplierNotifyError).HasMaxLength(500);
            e.Property(r => r.VerificationReference).HasMaxLength(30);
            e.Property(r => r.VerificationRemarks).HasMaxLength(1000);
            e.Property(r => r.VerifiedByOfficerName).HasMaxLength(150);

            e.HasIndex(r => r.ReferenceNumber).IsUnique();
            e.HasIndex(r => new { r.FarmerId, r.Status });
            e.HasIndex(r => new { r.Region, r.Status });

            e.HasOne(r => r.Farmer)
                .WithMany(f => f.SupplyRequests)
                .HasForeignKey(r => r.FarmerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ApprovedQuotation>(e =>
        {
            e.Property(q => q.SupplierName).IsRequired().HasMaxLength(150);
            e.Property(q => q.UnitPrice).HasColumnType("decimal(18,2)");
            e.Property(q => q.TotalPrice).HasColumnType("decimal(18,2)");
            e.Property(q => q.StockQuantity).HasColumnType("decimal(18,2)");
            e.Property(q => q.Suitability).IsRequired().HasMaxLength(30);
            e.Property(q => q.SuitabilityNotes).HasMaxLength(1000);

            // The same quotation can be received twice (Officer retries) without creating a duplicate row.
            e.HasIndex(q => new { q.SupplyRequestId, q.SourceQuotationId }).IsUnique();

            e.HasOne(q => q.SupplyRequest)
                .WithMany(r => r.Quotations)
                .HasForeignKey(q => q.SupplyRequestId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.Property(o => o.OrderNumber).IsRequired().HasMaxLength(30);
            e.Property(o => o.SupplierName).IsRequired().HasMaxLength(150);
            e.Property(o => o.ItemName).IsRequired().HasMaxLength(200);
            e.Property(o => o.Quantity).HasColumnType("decimal(18,2)");
            e.Property(o => o.UnitPrice).HasColumnType("decimal(18,2)");
            e.Property(o => o.TotalPrice).HasColumnType("decimal(18,2)");
            e.Property(o => o.DeliveryLocation).IsRequired().HasMaxLength(300);
            e.Property(o => o.DeliveryInstructions).HasMaxLength(500);
            e.Property(o => o.DeliveryNotes).HasMaxLength(500);
            e.Property(o => o.LastSupplierSyncError).HasMaxLength(500);

            e.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(o => o.SupplierSyncStatus).HasConversion<string>().HasMaxLength(20);

            e.HasIndex(o => o.OrderNumber).IsUnique();
            e.HasIndex(o => o.SupplyRequestId).IsUnique();   // one order per supply request
            e.HasIndex(o => new { o.FarmerId, o.Status });

            // Restrict everywhere: avoids SQL Server's "multiple cascade paths" error.
            e.HasOne(o => o.SupplyRequest)
                .WithOne(r => r.Order)
                .HasForeignKey<Order>(o => o.SupplyRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(o => o.Farmer)
                .WithMany(f => f.Orders)
                .HasForeignKey(o => o.FarmerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(o => o.ApprovedQuotation)
                .WithMany()
                .HasForeignKey(o => o.ApprovedQuotationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CropListing>(e =>
        {
            e.Property(c => c.CropName).IsRequired().HasMaxLength(100);
            e.Property(c => c.Variety).HasMaxLength(100);
            e.Property(c => c.Quantity).HasColumnType("decimal(18,2)");
            e.Property(c => c.Unit).IsRequired().HasMaxLength(20);
            e.Property(c => c.PricePerUnit).HasColumnType("decimal(18,2)");
            e.Property(c => c.Region).IsRequired().HasMaxLength(100);
            e.Property(c => c.PickupLocation).HasMaxLength(300);
            e.Property(c => c.Description).HasMaxLength(2000);
            e.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);

            e.HasIndex(c => new { c.Status, c.Region });
            e.HasIndex(c => c.CropName);

            e.HasOne(c => c.Farmer)
                .WithMany(f => f.CropListings)
                .HasForeignKey(c => c.FarmerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BuyerInquiry>(e =>
        {
            e.Property(i => i.InquirerName).IsRequired().HasMaxLength(150);
            e.Property(i => i.InquirerEmail).HasMaxLength(150);
            e.Property(i => i.InquirerPhone).HasMaxLength(20);
            e.Property(i => i.Message).IsRequired().HasMaxLength(2000);
            e.Property(i => i.OfferedPrice).HasColumnType("decimal(18,2)");
            e.Property(i => i.FarmerReply).HasMaxLength(2000);
            e.Property(i => i.InquirerType).HasConversion<string>().HasMaxLength(20);
            e.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);

            e.HasIndex(i => new { i.CropListingId, i.Status });

            e.HasOne(i => i.CropListing)
                .WithMany(c => c.Inquiries)
                .HasForeignKey(i => i.CropListingId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
