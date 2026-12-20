using SeatBooking.Application.Common;
using SeatBooking.Domain.Enums;

namespace SeatBooking.Tests.Bookings;

public class HoldSeatsTests
{
    private readonly TestData _data = new();

    [Fact]
    public async Task Holding_seats_marks_them_held_and_adds_up_category_prices()
    {
        var booking = await _data.Hold(_data.Alice, "A1", "B1");

        Assert.Equal("Pending", booking.Status);
        Assert.Equal(999 + 499, booking.TotalAmount);
        Assert.Equal(new[] { "A1", "B1" }, booking.Seats);
        Assert.NotNull(booking.HoldExpiresAt);
        Assert.Equal(SeatStatus.Held, _data.Seat("A1").Status);
        Assert.Equal(SeatStatus.Held, _data.Seat("B1").Status);
    }

    [Fact]
    public async Task Cannot_hold_a_seat_someone_else_is_holding()
    {
        await _data.Hold(_data.Alice, "A1");

        var ex = await Assert.ThrowsAsync<ConflictException>(() => _data.Hold(_data.Bob, "A1", "A2"));

        Assert.Contains("A1", ex.Message);
        Assert.Equal(SeatStatus.Available, _data.Seat("A2").Status);
    }

    [Fact]
    public async Task Expired_hold_of_another_user_does_not_block_the_seat()
    {
        var alices = await _data.Hold(_data.Alice, "A1");
        _data.ExpireHold(alices.Reference);

        var bobs = await _data.Hold(_data.Bob, "A1");

        Assert.Equal("Pending", bobs.Status);
        Assert.False(_data.Db.Bookings.Any(b => b.Reference == alices.Reference));
    }

    [Fact]
    public async Task Picking_seats_again_replaces_the_previous_hold()
    {
        var first = await _data.Hold(_data.Alice, "A1", "A2");

        var second = await _data.Hold(_data.Alice, "B3");

        Assert.Equal(SeatStatus.Available, _data.Seat("A1").Status);
        Assert.Equal(SeatStatus.Held, _data.Seat("B3").Status);
        Assert.Equal(1, _data.Db.Bookings.Count());
        Assert.NotEqual(first.Reference, second.Reference);
    }

    [Fact]
    public async Task Seat_from_a_different_event_is_rejected()
    {
        var request = new Application.Bookings.CreateBookingRequest
        {
            EventId = _data.Concert.Id,
            SeatIds = [_data.Seat("A1").Id, 99999]
        };

        await Assert.ThrowsAsync<BadRequestException>(() => _data.Bookings.HoldSeatsAsync(_data.Alice.Id, request));
    }

    [Fact]
    public async Task Cannot_book_an_event_that_already_started()
    {
        _data.Concert.StartsAt = DateTime.UtcNow.AddMinutes(-5);
        await _data.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<BadRequestException>(() => _data.Hold(_data.Alice, "A1"));
    }
}
