using System.ComponentModel.DataAnnotations;

namespace SeatBooking.Application.Bookings;

public class CreateBookingRequest
{
    [Range(1, int.MaxValue)]
    public int EventId { get; set; }

    [Required, MinLength(1), MaxLength(10)]
    public List<int> SeatIds { get; set; } = new();
}

public record BookingDto(
    int Id,
    string Reference,
    int EventId,
    string EventTitle,
    string Venue,
    DateTime EventStartsAt,
    string? EventImageUrl,
    string CustomerName,
    string CustomerEmail,
    List<string> Seats,
    decimal TotalAmount,
    string Status,
    bool CanCancel,
    DateTime CreatedAt,
    DateTime? HoldExpiresAt,
    DateTime? ConfirmedAt,
    DateTime? CancelledAt,
    DateTime? CheckedInAt,
    string? PaymentProvider,
    string? TicketCode);

public record PaymentOrderDto(
    string Mode,
    string? KeyId,
    string? OrderId,
    long AmountInPaise,
    string Currency,
    string CustomerName,
    string CustomerEmail,
    string Description);

public class ConfirmPaymentRequest
{
    public string? RazorpayOrderId { get; set; }
    public string? RazorpayPaymentId { get; set; }
    public string? RazorpaySignature { get; set; }
}

public class CheckInRequest
{
    [Required, MaxLength(100)]
    public string Code { get; set; } = string.Empty;
}

public record CheckInResultDto(bool AlreadyCheckedIn, BookingDto Booking);
