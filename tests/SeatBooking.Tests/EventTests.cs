using SeatBooking.Domain.Entities;

namespace SeatBooking.Tests;

public class EventTests
{
    [Fact]
    public void Categories_take_rows_from_front_to_back()
    {
        var ev = new Event();

        ev.AddCategory("VIP", 1499, rows: 2, seatsPerRow: 3);
        ev.AddCategory("Silver", 599, rows: 1, seatsPerRow: 3);

        Assert.Equal(9, ev.Seats.Count);
        Assert.All(ev.Seats.Where(s => s.Row is "A" or "B"), s => Assert.Equal("VIP", s.Category!.Name));
        Assert.All(ev.Seats.Where(s => s.Row == "C"), s => Assert.Equal("Silver", s.Category!.Name));
        Assert.Equal(new[] { "C1", "C2", "C3" }, ev.Categories.Last().Seats.Select(s => s.Label));
    }

    [Fact]
    public void Released_seat_is_available_again()
    {
        var seat = new Seat { Status = Domain.Enums.SeatStatus.Booked, BookingId = 5 };

        seat.Release();

        Assert.Equal(Domain.Enums.SeatStatus.Available, seat.Status);
        Assert.Null(seat.BookingId);
    }
}
