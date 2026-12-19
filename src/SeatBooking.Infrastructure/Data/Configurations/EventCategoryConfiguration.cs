using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SeatBooking.Domain.Entities;

namespace SeatBooking.Infrastructure.Data.Configurations;

public class EventCategoryConfiguration : IEntityTypeConfiguration<EventCategory>
{
    public void Configure(EntityTypeBuilder<EventCategory> builder)
    {
        builder.ToTable("EventCategories");

        builder.Property(c => c.Name).HasMaxLength(40).IsRequired();
        builder.Property(c => c.Price).HasPrecision(10, 2);

        builder.HasIndex(c => new { c.EventId, c.Name }).IsUnique();

        builder.HasOne(c => c.Event)
            .WithMany(e => e.Categories)
            .HasForeignKey(c => c.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        // NoAction: deleting an event already removes seats through Event -> Seat
        builder.HasMany(c => c.Seats)
            .WithOne(s => s.Category)
            .HasForeignKey(s => s.CategoryId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
