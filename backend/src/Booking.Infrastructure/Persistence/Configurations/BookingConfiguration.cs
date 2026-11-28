using Booking.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Infrastructure.Persistence.Configurations;

public sealed class BookingConfiguration : IEntityTypeConfiguration<BookingEntity>
{
    public void Configure(EntityTypeBuilder<BookingEntity> builder)
    {
        builder.ToTable("bookings");

        builder.HasKey(booking => booking.Id);

        builder.Property(booking => booking.Id)
            .HasColumnName("id")
            .HasConversion(
                id => id.Value,
                value => BookingId.Create(value).Value)
            .ValueGeneratedNever();

        builder.Property(booking => booking.ResourceId)
            .HasColumnName("resource_id")
            .HasMaxLength(100)
            .HasConversion(
                resourceId => resourceId.Value,
                value => ResourceId.Create(value).Value)
            .IsRequired();

        builder.ComplexProperty(booking => booking.Customer, customer =>
        {
            customer.Property(c => c.Name)
                .HasColumnName("customer_name")
                .HasMaxLength(Customer.MaxNameLength)
                .IsRequired();

            customer.Property(c => c.Email)
                .HasColumnName("customer_email")
                .HasMaxLength(255)
                .HasConversion(
                    email => email.Value,
                    value => Email.Create(value).Value)
                .IsRequired();
        });

        builder.ComplexProperty(booking => booking.Period, period =>
        {
            period.Property(p => p.Start)
                .HasColumnName("start_at")
                .IsRequired();

            period.Property(p => p.End)
                .HasColumnName("end_at")
                .IsRequired();
        });

        builder.Property(booking => booking.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(booking => booking.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(booking => booking.ConfirmedAt)
            .HasColumnName("confirmed_at");

        builder.Property(booking => booking.CancelledAt)
            .HasColumnName("cancelled_at");

        builder.Property(booking => booking.CancellationReason)
            .HasColumnName("cancellation_reason")
            .HasMaxLength(500);

        builder.Ignore(booking => booking.DomainEvents);

        builder.HasIndex(booking => new { booking.ResourceId, booking.Status })
            .HasDatabaseName("ix_bookings_resource_status");
    }
}
