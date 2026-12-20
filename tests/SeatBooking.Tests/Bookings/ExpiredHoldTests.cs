using SeatBooking.Domain.Enums;

namespace SeatBooking.Tests.Bookings;

public class ExpiredHoldTests
{
    private readonly TestData _data = new();

    [Fact]
    public async Task Cleanup_releases_only_expired_holds()
    {
        var expired = await _data.Hold(_data.Alice, "A1");
        await _data.Hold(_data.Bob, "A2");
        _data.ExpireHold(expired.Reference);

        var released = await _data.Bookings.ReleaseExpiredHoldsAsync();

        Assert.Equal(1, released);
        Assert.Equal(SeatStatus.Available, _data.Seat("A1").Status);
        Assert.Equal(SeatStatus.Held, _data.Seat("A2").Status);
    }

    [Fact]
    public async Task Cleanup_refunds_a_hold_that_was_paid_but_never_confirmed()
    {
        _data.Payments.IsEnabled = true;
        var hold = await _data.Hold(_data.Alice, "A1");
        var order = await _data.Bookings.CreatePaymentOrderAsync(hold.Reference, _data.Alice.Id);
        _data.Payments.PaidOrders[order.OrderId!] = "pay_late";
        _data.ExpireHold(hold.Reference);

        await _data.Bookings.ReleaseExpiredHoldsAsync();

        Assert.Equal(new[] { "pay_late" }, _data.Payments.Refunds);
        Assert.Equal(SeatStatus.Available, _data.Seat("A1").Status);
    }
}
