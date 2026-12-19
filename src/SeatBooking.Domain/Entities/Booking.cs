using SeatBooking.Domain.Enums;

namespace SeatBooking.Domain.Entities;

public class Booking
{
    public int Id { get; set; }

    public string Reference { get; set; } = string.Empty;

    public int EventId { get; set; }

    public int UserId { get; set; }

    public decimal TotalAmount { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    // seats are released on cancel, so the labels are kept here for the ticket history
    public string SeatLabels { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? HoldExpiresAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime? CheckedInAt { get; set; }

    public string? PaymentProvider { get; set; }
    public string? PaymentOrderId { get; set; }
    public string? PaymentId { get; set; }
    public string? RefundId { get; set; }

    public Event? Event { get; set; }
    public User? User { get; set; }
    public ICollection<Seat> Seats { get; set; } = new List<Seat>();

    public bool IsHoldExpired(DateTime now) => Status == BookingStatus.Pending && HoldExpiresAt <= now;
}
