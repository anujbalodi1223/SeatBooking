using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SeatBooking.Domain.Entities;

namespace SeatBooking.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(u => u.Name).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(150).IsRequired();
        builder.Property(u => u.PasswordHash).IsRequired();
        builder.Property(u => u.Role).HasMaxLength(20).IsRequired();

        builder.Property(u => u.PasswordResetTokenHash).HasMaxLength(64);

        builder.HasIndex(u => u.Email).IsUnique();
        builder.HasIndex(u => u.PasswordResetTokenHash);
    }
}
