using SeatBooking.Application.Bookings;
using SeatBooking.Application.Common;
using SeatBooking.Domain.Enums;

namespace SeatBooking.Tests.Bookings;

public class CancelAndCheckInTests
{
    private readonly TestData _data = new();

    private async Task<BookingDto> BookPaid(params string[] seats)
    {
        _data.Payments.IsEnabled = true;
        var hold = await _data.Hold(_data.Alice, seats);
        var order = await _data.Bookings.CreatePaymentOrderAsync(hold.Reference, _data.Alice.Id);

        return await _data.Bookings.ConfirmAsync(hold.Reference, _data.Alice.Id, new ConfirmPaymentRequest
        {
            RazorpayOrderId = order.OrderId,
            RazorpayPaymentId = "pay_abc",
            RazorpaySignature = "signature"
        });
    }

    [Fact]
    public async Task Cancelling_frees_the_seats_and_refunds_the_payment()
    {
        var booking = await BookPaid("A1", "A2");

        var cancelled = await _data.Bookings.CancelAsync(booking.Reference, _data.Alice.Id, isAdmin: false);

        Assert.Equal("Cancelled", cancelled.Status);
        Assert.Null(cancelled.TicketCode);
        Assert.Equal(SeatStatus.Available, _data.Seat("A1").Status);
        Assert.Equal(new[] { "pay_abc" }, _data.Payments.Refunds);
    }

    [Fact]
    public async Task Cannot_cancel_less_than_two_hours_before_the_event()
    {
        var booking = await BookPaid("A1");
        _data.Concert.StartsAt = DateTime.UtcNow.AddHours(1);
        await _data.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<BadRequestException>(() =>
            _data.Bookings.CancelAsync(booking.Reference, _data.Alice.Id, isAdmin: false));
    }

    [Fact]
    public async Task Users_cannot_cancel_someone_elses_booking_but_admins_can()
    {
        var booking = await BookPaid("A1");

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _data.Bookings.CancelAsync(booking.Reference, _data.Bob.Id, isAdmin: false));

        var cancelled = await _data.Bookings.CancelAsync(booking.Reference, _data.Bob.Id, isAdmin: true);
        Assert.Equal("Cancelled", cancelled.Status);
    }

    [Fact]
    public async Task Other_users_cannot_see_a_booking()
    {
        var booking = await BookPaid("A1");

        Assert.Null(await _data.Bookings.GetByReferenceAsync(booking.Reference, _data.Bob.Id, isAdmin: false));
        Assert.NotNull(await _data.Bookings.GetByReferenceAsync(booking.Reference, _data.Alice.Id, isAdmin: false));
    }

    [Fact]
    public async Task Ticket_can_be_checked_in_only_once()
    {
        var booking = await BookPaid("A1");

        var first = await _data.Bookings.CheckInAsync(booking.TicketCode!);
        var second = await _data.Bookings.CheckInAsync(booking.TicketCode!);

        Assert.False(first.AlreadyCheckedIn);
        Assert.True(second.AlreadyCheckedIn);
    }

    [Fact]
    public async Task Fake_ticket_code_is_rejected()
    {
        var booking = await BookPaid("A1");
        var forged = $"SB.{booking.Reference}.0000000000000000";

        await Assert.ThrowsAsync<BadRequestException>(() => _data.Bookings.CheckInAsync(forged));
    }

    [Fact]
    public async Task Cancelled_ticket_cannot_be_checked_in()
    {
        var booking = await BookPaid("A1");
        await _data.Bookings.CancelAsync(booking.Reference, _data.Alice.Id, isAdmin: false);

        await Assert.ThrowsAsync<ConflictException>(() => _data.Bookings.CheckInAsync(booking.TicketCode!));
    }
}
