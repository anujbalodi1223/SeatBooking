using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SeatBooking.Domain.Entities;

namespace SeatBooking.Infrastructure.Data.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.Property(b => b.Reference).HasMaxLength(20).IsRequired();
        builder.Property(b => b.TotalAmount).HasPrecision(10, 2);
        builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(b => b.SeatLabels).HasMaxLength(200).IsRequired();
        builder.Property(b => b.PaymentProvider).HasMaxLength(20);
        builder.Property(b => b.PaymentOrderId).HasMaxLength(50);
        builder.Property(b => b.PaymentId).HasMaxLength(50);
        builder.Property(b => b.RefundId).HasMaxLength(50);

        builder.HasIndex(b => new { b.Status, b.HoldExpiresAt });

        builder.HasIndex(b => b.Reference).IsUnique();

        // Restrict to avoid multiple cascade paths (Event -> Seat already cascades)
        builder.HasOne(b => b.Event)
            .WithMany()
            .HasForeignKey(b => b.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.User)
            .WithMany(u => u.Bookings)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(b => b.Seats)
            .WithOne(s => s.Booking)
            .HasForeignKey(s => s.BookingId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
