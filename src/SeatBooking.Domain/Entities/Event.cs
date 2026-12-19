namespace SeatBooking.Domain.Entities;

public class Event
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Venue { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; }

    public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<EventCategory> Categories { get; set; } = new List<EventCategory>();
    public ICollection<Seat> Seats { get; set; } = new List<Seat>();

    // categories are laid out front to back, e.g. Gold (2 rows) -> A, B; Silver (3 rows) -> C, D, E
    public void AddCategory(string name, decimal price, int rows, int seatsPerRow)
    {
        var category = new EventCategory { Name = name, Price = price, SortOrder = Categories.Count };
        Categories.Add(category);

        var firstRow = Seats.Select(s => s.Row).Distinct().Count();

        for (int r = firstRow; r < firstRow + rows; r++)
        {
            var rowLabel = ((char)('A' + r)).ToString();

            for (int n = 1; n <= seatsPerRow; n++)
            {
                var seat = new Seat { Row = rowLabel, Number = n, Category = category };
                Seats.Add(seat);
                category.Seats.Add(seat);
            }
        }
    }
}
