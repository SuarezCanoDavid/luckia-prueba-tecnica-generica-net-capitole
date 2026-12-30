using Microsoft.EntityFrameworkCore;

namespace Booking.Notifications.Worker.Persistence;

public sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : DbContext(options)
{
    public const string SchemaName = "notifications";

    public DbSet<NotificationRecord> Notifications => Set<NotificationRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);

        modelBuilder.Entity<NotificationRecord>(entity =>
        {
            entity.ToTable("notifications");

            entity.HasKey(record => record.EventId);

            entity.Property(record => record.EventId)
                .HasColumnName("event_id")
                .ValueGeneratedNever();

            entity.Property(record => record.EventType)
                .HasColumnName("event_type")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(record => record.CorrelationId)
                .HasColumnName("correlation_id")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(record => record.BookingId)
                .HasColumnName("booking_id")
                .IsRequired();

            entity.Property(record => record.ResourceId)
                .HasColumnName("resource_id")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(record => record.StartAt)
                .HasColumnName("start_at")
                .IsRequired();

            entity.Property(record => record.EndAt)
                .HasColumnName("end_at")
                .IsRequired();

            entity.Property(record => record.CustomerEmail)
                .HasColumnName("customer_email")
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(record => record.Reason)
                .HasColumnName("reason")
                .HasMaxLength(500);

            entity.Property(record => record.OccurredAtUtc)
                .HasColumnName("occurred_at_utc")
                .IsRequired();

            entity.Property(record => record.ProcessedAtUtc)
                .HasColumnName("processed_at_utc")
                .IsRequired();
        });
    }
}
