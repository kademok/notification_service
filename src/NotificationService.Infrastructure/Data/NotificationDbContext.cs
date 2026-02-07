using Microsoft.EntityFrameworkCore;
using NotificationService.Core.Entities;

namespace NotificationService.Infrastructure.Data;

public class NotificationDbContext : DbContext
{
    public NotificationDbContext(DbContextOptions<NotificationDbContext> options) : base(options)
    {
    }

    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationAttempt> NotificationAttempts => Set<NotificationAttempt>();
    public DbSet<Template> Templates => Set<Template>();
    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Notification Configuration
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RecipientId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.RecipientEmail).HasMaxLength(256);
            entity.Property(e => e.RecipientPhone).HasMaxLength(20);
            entity.Property(e => e.RecipientDeviceToken).HasMaxLength(500);
            entity.Property(e => e.Subject).HasMaxLength(500);
            entity.Property(e => e.DeduplicationKey).HasMaxLength(100);
            entity.Property(e => e.BatchId).HasMaxLength(50);
            entity.Property(e => e.ExternalId).HasMaxLength(100);
            
            entity.HasIndex(e => e.RecipientId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.Priority);
            entity.HasIndex(e => e.DeduplicationKey).IsUnique().HasFilter("[DeduplicationKey] IS NOT NULL");
            entity.HasIndex(e => e.ScheduledAt);
            entity.HasIndex(e => new { e.Status, e.Type });
            
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(e => e.Template)
                .WithMany()
                .HasForeignKey(e => e.TemplateId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(e => e.Attempts)
                .WithOne(a => a.Notification)
                .HasForeignKey(a => a.NotificationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // NotificationAttempt Configuration
        modelBuilder.Entity<NotificationAttempt>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ExternalId).HasMaxLength(100);
            
            entity.HasIndex(e => e.NotificationId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => new { e.NotificationId, e.AttemptNumber });
            
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // Template Configuration
        modelBuilder.Entity<Template>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Subject).HasMaxLength(500);
            entity.Property(e => e.Content).IsRequired();
            
            entity.HasIndex(e => e.Code);
            entity.HasIndex(e => new { e.Code, e.Language, e.Version }).IsUnique();
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.IsActive);
            
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // UserPreference Configuration
        modelBuilder.Entity<UserPreference>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.TimeZone).HasMaxLength(50);
            
            entity.HasIndex(e => new { e.UserId, e.NotificationType }).IsUnique();
            entity.HasIndex(e => e.UserId);
            
            entity.HasQueryFilter(e => !e.IsDeleted);
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            if (entry.Entity is Core.Common.BaseEntity baseEntity)
            {
                if (entry.State == EntityState.Added)
                {
                    baseEntity.CreatedAt = DateTime.UtcNow;
                }
                else if (entry.State == EntityState.Modified)
                {
                    baseEntity.UpdatedAt = DateTime.UtcNow;
                }
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
