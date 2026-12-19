using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SeatBooking.Domain.Entities;

namespace SeatBooking.Infrastructure.Data.Configurations;

public class SeatConfiguration : IEntityTypeConfiguration<Seat>
{
    public void Configure(EntityTypeBuilder<Seat> builder)
    {
        builder.Property(s => s.Row).HasMaxLength(2).IsRequired();
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.RowVersion).IsRowVersion();

        builder.Ignore(s => s.Label);

        builder.HasIndex(s => new { s.EventId, s.Row, s.Number }).IsUnique();
    }
}
