using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SeatBooking.Domain.Entities;
using SeatBooking.Infrastructure.Data;

namespace SeatBooking.Server;

public static class DevDatabaseSetup
{
    private const string AdminEmail = "admin@seatbooking.dev";
    private const string AdminPassword = "Admin@123";

    public static async Task RunAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();

        if (!db.Database.GetMigrations().Any())
        {
            logger.LogWarning("No migrations found. Run Add-Migration InitialCreate first (see README).");
            return;
        }

        await db.Database.MigrateAsync();

        await SeedAdminAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>(), logger);
        await SeedEventsAsync(db, logger);
    }

    private static async Task SeedAdminAsync(AppDbContext db, IPasswordHasher<User> hasher, ILogger logger)
    {
        if (await db.Users.AnyAsync(u => u.Role == Roles.Admin))
            return;

        var admin = new User { Name = "Admin", Email = AdminEmail, Role = Roles.Admin };
        admin.PasswordHash = hasher.HashPassword(admin, AdminPassword);

        db.Users.Add(admin);
        await db.SaveChangesAsync();

        logger.LogInformation("Created dev admin account {Email}", AdminEmail);
    }

    private static async Task SeedEventsAsync(AppDbContext db, ILogger logger)
    {
        if (await db.Events.AnyAsync())
            return;

        var standup = new Event
        {
            Title = "Standup Comedy Night",
            Description = "An evening with three local comics.",
            Venue = "Habitat Studio, Delhi",
            StartsAt = DateTime.UtcNow.Date.AddDays(10).AddHours(14)
        };
        standup.AddCategory("Front Row", 799, 2, 10);
        standup.AddCategory("Regular", 499, 4, 10);

        var concert = new Event
        {
            Title = "Indie Music Live",
            Description = "Live set by two indie bands.",
            Venue = "Hard Rock Cafe, Gurugram",
            StartsAt = DateTime.UtcNow.Date.AddDays(20).AddHours(13)
        };
        concert.AddCategory("VIP", 1499, 2, 12);
        concert.AddCategory("Gold", 999, 3, 12);
        concert.AddCategory("Silver", 599, 3, 12);

        db.Events.AddRange(standup, concert);
        await db.SaveChangesAsync();

        logger.LogInformation("Added sample events");
    }
}
