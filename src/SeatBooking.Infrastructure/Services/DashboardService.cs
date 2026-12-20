using Microsoft.EntityFrameworkCore;
using SeatBooking.Application.Dashboard;
using SeatBooking.Domain.Enums;
using SeatBooking.Infrastructure.Data;

namespace SeatBooking.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private const int Days = 14;

    private readonly AppDbContext _db;

    public DashboardService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardDto> GetAsync(int utcOffsetMinutes, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var confirmed = _db.Bookings.AsNoTracking().Where(b => b.Status == BookingStatus.Confirmed);

        var totalRevenue = await confirmed.SumAsync(b => (decimal?)b.TotalAmount, ct) ?? 0;
        var confirmedCount = await confirmed.CountAsync(ct);
        var checkedIn = await confirmed.CountAsync(b => b.CheckedInAt != null, ct);
        var cancelledCount = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.Cancelled, ct);
        var ticketsSold = await _db.Seats.CountAsync(s => s.Status == SeatStatus.Booked, ct);
        var upcomingEvents = await _db.Events.CountAsync(e => e.StartsAt > now, ct);

        // last 14 days in the admin's own time zone, so "today" matches their clock
        var offset = TimeSpan.FromMinutes(utcOffsetMinutes);
        var today = DateOnly.FromDateTime(now + offset);
        var firstDay = today.AddDays(-(Days - 1));
        var fromUtc = firstDay.ToDateTime(TimeOnly.MinValue) - offset;

        var recent = await confirmed
            .Where(b => b.ConfirmedAt >= fromUtc)
            .Select(b => new { b.ConfirmedAt, b.TotalAmount, Tickets = b.Seats.Count })
            .ToListAsync(ct);

        var revenueByDay = Enumerable.Range(0, Days)
            .Select(i => firstDay.AddDays(i))
            .Select(day =>
            {
                var sales = recent.Where(r => DateOnly.FromDateTime(r.ConfirmedAt!.Value + offset) == day).ToList();
                return new DailyRevenueDto(day, sales.Sum(r => r.TotalAmount), sales.Sum(r => r.Tickets));
            })
            .ToList();

        // sort on the anonymous type: EF can't translate ordering by a property of a record built with a constructor
        var byCategory = (await _db.Seats
                .AsNoTracking()
                .Where(s => s.Status == SeatStatus.Booked)
                .GroupBy(s => s.Category!.Name)
                .Select(g => new { Name = g.Key, Revenue = g.Sum(s => s.Category!.Price), Tickets = g.Count() })
                .OrderByDescending(c => c.Revenue)
                .ToListAsync(ct))
            .Select(c => new CategoryRevenueDto(c.Name, c.Revenue, c.Tickets))
            .ToList();

        var events = await _db.Events
            .AsNoTracking()
            .OrderByDescending(e => e.StartsAt > now)
            .ThenBy(e => e.StartsAt)
            .Select(e => new EventStatsDto(
                e.Id,
                e.Title,
                e.StartsAt,
                e.Seats.Count,
                e.Seats.Count(s => s.Status == SeatStatus.Booked),
                e.Seats.Count(s => s.Status == SeatStatus.Held),
                _db.Bookings.Count(b => b.EventId == e.Id && b.Status == BookingStatus.Confirmed && b.CheckedInAt != null),
                _db.Bookings.Where(b => b.EventId == e.Id && b.Status == BookingStatus.Confirmed).Sum(b => (decimal?)b.TotalAmount) ?? 0))
            .ToListAsync(ct);

        return new DashboardDto(totalRevenue, ticketsSold, confirmedCount, cancelledCount, checkedIn, upcomingEvents,
            revenueByDay, byCategory, events);
    }
}
