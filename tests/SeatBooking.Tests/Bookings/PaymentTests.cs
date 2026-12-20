using SeatBooking.Application.Bookings;
using SeatBooking.Application.Common;
using SeatBooking.Domain.Enums;

namespace SeatBooking.Tests.Bookings;

public class PaymentTests
{
    private readonly TestData _data = new();

    private static ConfirmPaymentRequest RazorpayResponse(string orderId) => new()
    {
        RazorpayOrderId = orderId,
        RazorpayPaymentId = "pay_123",
        RazorpaySignature = "signature"
    };

    [Fact]
    public async Task Demo_payment_confirms_the_booking_and_sends_an_email()
    {
        var hold = await _data.Hold(_data.Alice, "A1");

        var booking = await _data.Bookings.ConfirmAsync(hold.Reference, _data.Alice.Id, new ConfirmPaymentRequest());

        Assert.Equal("Confirmed", booking.Status);
        Assert.Equal("Demo", booking.PaymentProvider);
        Assert.NotNull(booking.TicketCode);
        Assert.Equal(SeatStatus.Booked, _data.Seat("A1").Status);
        Assert.Single(_data.Emails.Sent);
    }

    [Fact]
    public async Task Razorpay_order_is_created_once_per_booking()
    {
        _data.Payments.IsEnabled = true;
        var hold = await _data.Hold(_data.Alice, "A1");

        var first = await _data.Bookings.CreatePaymentOrderAsync(hold.Reference, _data.Alice.Id);
        var second = await _data.Bookings.CreatePaymentOrderAsync(hold.Reference, _data.Alice.Id);

        Assert.Equal("razorpay", first.Mode);
        Assert.Equal(99900, first.AmountInPaise);
        Assert.Equal(first.OrderId, second.OrderId);
    }

    [Fact]
    public async Task Payment_with_a_wrong_signature_is_rejected()
    {
        _data.Payments.IsEnabled = true;
        _data.Payments.SignatureIsValid = false;
        var hold = await _data.Hold(_data.Alice, "A1");
        var order = await _data.Bookings.CreatePaymentOrderAsync(hold.Reference, _data.Alice.Id);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            _data.Bookings.ConfirmAsync(hold.Reference, _data.Alice.Id, RazorpayResponse(order.OrderId!)));

        Assert.Equal(SeatStatus.Held, _data.Seat("A1").Status);
    }

    [Fact]
    public async Task Payment_after_the_hold_expired_is_refunded()
    {
        _data.Payments.IsEnabled = true;
        var hold = await _data.Hold(_data.Alice, "A1");
        var order = await _data.Bookings.CreatePaymentOrderAsync(hold.Reference, _data.Alice.Id);
        _data.ExpireHold(hold.Reference);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _data.Bookings.ConfirmAsync(hold.Reference, _data.Alice.Id, RazorpayResponse(order.OrderId!)));

        Assert.Equal(new[] { "pay_123" }, _data.Payments.Refunds);
    }

    [Fact]
    public async Task Sync_confirms_a_booking_that_was_paid_but_never_confirmed()
    {
        _data.Payments.IsEnabled = true;
        var hold = await _data.Hold(_data.Alice, "A1");
        var order = await _data.Bookings.CreatePaymentOrderAsync(hold.Reference, _data.Alice.Id);
        _data.Payments.PaidOrders[order.OrderId!] = "pay_999";

        var booking = await _data.Bookings.SyncPaymentAsync(hold.Reference, _data.Alice.Id);

        Assert.Equal("Confirmed", booking.Status);
        Assert.Equal("Razorpay", booking.PaymentProvider);
    }

    [Fact]
    public async Task Sync_leaves_the_booking_pending_when_nothing_was_paid()
    {
        _data.Payments.IsEnabled = true;
        var hold = await _data.Hold(_data.Alice, "A1");
        await _data.Bookings.CreatePaymentOrderAsync(hold.Reference, _data.Alice.Id);

        var booking = await _data.Bookings.SyncPaymentAsync(hold.Reference, _data.Alice.Id);

        Assert.Equal("Pending", booking.Status);
        Assert.Empty(_data.Emails.Sent);
    }

    [Fact]
    public async Task Users_cannot_pay_for_someone_elses_booking()
    {
        var hold = await _data.Hold(_data.Alice, "A1");

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _data.Bookings.ConfirmAsync(hold.Reference, _data.Bob.Id, new ConfirmPaymentRequest()));
    }
}
