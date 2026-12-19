using System.ComponentModel.DataAnnotations;

namespace SeatBooking.Application.Events;

public record EventSummaryDto(
    int Id,
    string Title,
    string Venue,
    DateTime StartsAt,
    decimal MinPrice,
    decimal MaxPrice,
    string? ImageUrl,
    int TotalSeats,
    int AvailableSeats);

public record SeatDto(int Id, string Label, string Row, int Number, string Status, int CategoryId);

public record CategoryDto(int Id, string Name, decimal Price, string Rows, int TotalSeats, int AvailableSeats);

public record EventDetailsDto(
    int Id,
    string Title,
    string? Description,
    string Venue,
    DateTime StartsAt,
    string? ImageUrl,
    List<CategoryDto> Categories,
    List<SeatDto> Seats);

public abstract class EventInfoRequest
{
    [Required, MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Required, MaxLength(200)]
    public string Venue { get; set; } = string.Empty;

    [Required]
    public DateTime StartsAt { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }
}

public class NewCategoryRequest
{
    [Required, MaxLength(40)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 100000)]
    public decimal Price { get; set; }

    [Range(1, 26)]
    public int Rows { get; set; }
}

public class CreateEventRequest : EventInfoRequest
{
    [Range(1, 50)]
    public int SeatsPerRow { get; set; }

    [Required, MinLength(1), MaxLength(5)]
    public List<NewCategoryRequest> Categories { get; set; } = new();
}

public class CategoryUpdateRequest
{
    public int Id { get; set; }

    [Required, MaxLength(40)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 100000)]
    public decimal Price { get; set; }
}

public class UpdateEventRequest : EventInfoRequest
{
    [Required, MinLength(1)]
    public List<CategoryUpdateRequest> Categories { get; set; } = new();
}

public record ImageUploadResult(string Url);
