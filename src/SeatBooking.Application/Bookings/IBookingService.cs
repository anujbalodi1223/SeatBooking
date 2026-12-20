namespace SeatBooking.Application.Bookings;

public interface IBookingService
{
    Task<BookingDto> HoldSeatsAsync(int userId, CreateBookingRequest request, CancellationToken ct = default);

    Task<PaymentOrderDto> CreatePaymentOrderAsync(string reference, int userId, CancellationToken ct = default);

    Task<BookingDto> ConfirmAsync(string reference, int userId, ConfirmPaymentRequest request, CancellationToken ct = default);

    // asks the payment gateway if the booking was paid, in case the browser never told us
    Task<BookingDto> SyncPaymentAsync(string reference, int userId, CancellationToken ct = default);

    Task ReleaseHoldAsync(string reference, int userId, CancellationToken ct = default);

    Task<BookingDto?> GetByReferenceAsync(string reference, int userId, bool isAdmin, CancellationToken ct = default);

    Task<List<BookingDto>> GetForUserAsync(int userId, CancellationToken ct = default);

    Task<BookingDto> CancelAsync(string reference, int userId, bool isAdmin, CancellationToken ct = default);

    Task<CheckInResultDto> CheckInAsync(string code, CancellationToken ct = default);

    Task<int> ReleaseExpiredHoldsAsync(CancellationToken ct = default);
}
