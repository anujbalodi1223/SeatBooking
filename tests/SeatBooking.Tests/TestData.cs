using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SeatBooking.Application.Bookings;
using SeatBooking.Domain.Entities;
using SeatBooking.Infrastructure.Data;
using SeatBooking.Infrastructure.Notifications;
using SeatBooking.Infrastructure.Services;
using SeatBooking.Infrastructure.Tickets;
using SeatBooking.Tests.Fakes;

namespace SeatBooking.Tests;

// Every test gets its own in-memory database with two users and one event:
// row A = Gold (999), row B = Silver (499), 4 seats each.
public class TestData
{
    public AppDbContext Db { get; }
    public FakePaymentGateway Payments { get; } = new();
    public FakeEmailQueue Emails { get; } = new();
    public TicketCodeService Tickets { get; }
    public BookingService Bookings { get; }

    public User Alice { get; }
    public User Bob { get; }
    public Event Concert { get; }

    public TestData()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        Db = new AppDbContext(options);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Tickets:Key"] = "test-ticket-key-that-is-long-enough-123"
            })
            .Build();

        Tickets = new TicketCodeService(config);

        Bookings = new BookingService(
            Db,
            Payments,
            Tickets,
            Emails,
            new EmailTemplates(Options.Create(new EmailOptions())),
            NullLogger<BookingService>.Instance);

        Alice = new User { Name = "Alice", Email = "alice@test.com" };
        Bob = new User { Name = "Bob", Email = "bob@test.com" };

        Concert = new Event
        {
            Title = "Test Concert",
            Venue = "Test Hall",
            StartsAt = DateTime.UtcNow.AddDays(3)
        };
        Concert.AddCategory("Gold", 999, rows: 1, seatsPerRow: 4);
        Concert.AddCategory("Silver", 499, rows: 1, seatsPerRow: 4);

        Db.AddRange(Alice, Bob, Concert);
        Db.SaveChanges();
    }

    public List<int> SeatIds(params string[] labels) =>
        Concert.Seats.Where(s => labels.Contains(s.Label)).Select(s => s.Id).ToList();

    public Seat Seat(string label) => Concert.Seats.Single(s => s.Label == label);

    public Task<BookingDto> Hold(User user, params string[] labels) =>
        Bookings.HoldSeatsAsync(user.Id, new() { EventId = Concert.Id, SeatIds = SeatIds(labels) });

    public void ExpireHold(string reference)
    {
        var booking = Db.Bookings.Single(b => b.Reference == reference);
        booking.HoldExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        Db.SaveChanges();
    }
}
