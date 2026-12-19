namespace SeatBooking.Domain.Entities;

public class EventCategory
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }

    // 0 = closest to the stage
    public int SortOrder { get; set; }

    public Event? Event { get; set; }
    public ICollection<Seat> Seats { get; set; } = new List<Seat>();
}
