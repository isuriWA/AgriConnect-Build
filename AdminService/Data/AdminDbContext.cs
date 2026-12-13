using AdminService.Entities;
using Microsoft.EntityFrameworkCore;

namespace AdminService.Data;

public class AdminDbContext : DbContext
{
    public AdminDbContext(DbContextOptions<AdminDbContext> options) : base(options)
    {
    }

    public DbSet<AdminUser> Admins => Set<AdminUser>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AdminUser>(e =>
        {
            e.Property(a => a.FullName).IsRequired().HasMaxLength(100);
            e.Property(a => a.Email).IsRequired().HasMaxLength(150);
            e.Property(a => a.PasswordHash).IsRequired().HasMaxLength(500);

            e.HasIndex(a => a.Email).IsUnique();
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.Property(l => l.AdminName).IsRequired().HasMaxLength(100);
            e.Property(l => l.Action).IsRequired().HasMaxLength(100);
            e.Property(l => l.TargetService).IsRequired().HasMaxLength(30);
            e.Property(l => l.TargetType).IsRequired().HasMaxLength(50);
            e.Property(l => l.TargetId).HasMaxLength(50);
            e.Property(l => l.Details).HasMaxLength(1000);

            e.HasIndex(l => l.CreatedAt);

            e.HasOne(l => l.Admin)
                .WithMany(a => a.AuditLogs)
                .HasForeignKey(l => l.AdminId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
