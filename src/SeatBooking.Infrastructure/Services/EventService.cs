using Microsoft.EntityFrameworkCore;
using SeatBooking.Application.Common;
using SeatBooking.Application.Events;
using SeatBooking.Domain.Entities;
using SeatBooking.Domain.Enums;
using SeatBooking.Infrastructure.Data;

namespace SeatBooking.Infrastructure.Services;

public class EventService : IEventService
{
    private const int MaxRows = 26;

    private readonly AppDbContext _db;
    private readonly IImageStorage _imageStorage;

    public EventService(AppDbContext db, IImageStorage imageStorage)
    {
        _db = db;
        _imageStorage = imageStorage;
    }

    public async Task<List<EventSummaryDto>> GetUpcomingAsync(CancellationToken ct = default)
    {
        return await _db.Events
            .AsNoTracking()
            .Where(e => e.StartsAt > DateTime.UtcNow)
            .OrderBy(e => e.StartsAt)
            .Select(e => new EventSummaryDto(
                e.Id,
                e.Title,
                e.Venue,
                e.StartsAt,
                e.Categories.Min(c => (decimal?)c.Price) ?? 0,
                e.Categories.Max(c => (decimal?)c.Price) ?? 0,
                e.ImageUrl,
                e.Seats.Count,
                e.Seats.Count(s => s.Status == SeatStatus.Available)))
            .ToListAsync(ct);
    }

    public async Task<EventDetailsDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var ev = await _db.Events
            .AsNoTracking()
            .AsSplitQuery()
            .Include(e => e.Categories)
            .Include(e => e.Seats)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        return ev is null ? null : ToDetails(ev);
    }

    public async Task<EventDetailsDto> CreateAsync(CreateEventRequest request, CancellationToken ct = default)
    {
        var names = request.Categories.Select(c => c.Name.Trim().ToLower()).ToList();
        if (names.Distinct().Count() != names.Count)
            throw new BadRequestException("Category names must be different.");

        if (request.Categories.Sum(c => c.Rows) > MaxRows)
            throw new BadRequestException($"An event can have at most {MaxRows} rows (A to Z).");

        var ev = new Event
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Venue = request.Venue.Trim(),
            StartsAt = request.StartsAt,
            ImageUrl = CleanUrl(request.ImageUrl)
        };

        foreach (var category in request.Categories)
        {
            ev.AddCategory(category.Name.Trim(), category.Price, category.Rows, request.SeatsPerRow);
        }

        _db.Events.Add(ev);
        await _db.SaveChangesAsync(ct);

        return ToDetails(ev);
    }

    public async Task<EventDetailsDto> UpdateAsync(int id, UpdateEventRequest request, CancellationToken ct = default)
    {
        var ev = await _db.Events
            .AsSplitQuery()
            .Include(e => e.Categories)
            .Include(e => e.Seats)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Event not found.");

        if (ev.StartsAt <= DateTime.UtcNow)
            throw new BadRequestException("This event has already started and can't be edited.");

        var sentIds = request.Categories.Select(c => c.Id).OrderBy(x => x);
        if (!sentIds.SequenceEqual(ev.Categories.Select(c => c.Id).OrderBy(x => x)))
            throw new BadRequestException("Categories can be renamed or repriced, but not added or removed.");

        var names = request.Categories.Select(c => c.Name.Trim().ToLower()).ToList();
        if (names.Distinct().Count() != names.Count)
            throw new BadRequestException("Category names must be different.");

        var oldImage = ev.ImageUrl;

        ev.Title = request.Title.Trim();
        ev.Description = request.Description?.Trim();
        ev.Venue = request.Venue.Trim();
        ev.StartsAt = request.StartsAt;
        ev.ImageUrl = CleanUrl(request.ImageUrl);

        foreach (var change in request.Categories)
        {
            var category = ev.Categories.First(c => c.Id == change.Id);
            category.Name = change.Name.Trim();
            category.Price = change.Price;
        }

        await _db.SaveChangesAsync(ct);

        if (oldImage is not null && oldImage != ev.ImageUrl)
            _imageStorage.DeleteEventImage(oldImage);

        return ToDetails(ev);
    }

    private static string? CleanUrl(string? url) => string.IsNullOrWhiteSpace(url) ? null : url.Trim();

    private static EventDetailsDto ToDetails(Event ev)
    {
        var seats = ev.Seats
            .OrderBy(s => s.Row)
            .ThenBy(s => s.Number)
            .ToList();

        var categories = ev.Categories
            .OrderBy(c => c.SortOrder)
            .Select(c =>
            {
                var own = seats.Where(s => s.CategoryId == c.Id).ToList();
                var rows = own.Select(s => s.Row).Distinct().OrderBy(r => r).ToList();
                var rowText = rows.Count == 0 ? "" : rows.Count == 1 ? rows[0] : $"{rows[0]}-{rows[^1]}";

                return new CategoryDto(c.Id, c.Name, c.Price, rowText, own.Count,
                    own.Count(s => s.Status == SeatStatus.Available));
            })
            .ToList();

        var seatDtos = seats
            .Select(s => new SeatDto(s.Id, s.Label, s.Row, s.Number, s.Status.ToString(), s.CategoryId))
            .ToList();

        return new EventDetailsDto(ev.Id, ev.Title, ev.Description, ev.Venue, ev.StartsAt, ev.ImageUrl, categories, seatDtos);
    }
}
