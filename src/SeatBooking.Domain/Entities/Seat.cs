using SeatBooking.Domain.Enums;

namespace SeatBooking.Domain.Entities;

public class Seat
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public int CategoryId { get; set; }
    public string Row { get; set; } = string.Empty;
    public int Number { get; set; }
    public SeatStatus Status { get; set; } = SeatStatus.Available;

    public int? BookingId { get; set; }

    // concurrency token, stops two people booking the same seat
    public byte[] RowVersion { get; set; } = [];

    public Event? Event { get; set; }
    public EventCategory? Category { get; set; }
    public Booking? Booking { get; set; }

    public string Label => $"{Row}{Number}";

    public void Release()
    {
        Status = SeatStatus.Available;
        BookingId = null;
        Booking = null;
    }
}
