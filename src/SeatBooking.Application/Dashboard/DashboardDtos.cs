namespace SeatBooking.Application.Dashboard;

public record DashboardDto(
    decimal TotalRevenue,
    int TicketsSold,
    int ConfirmedBookings,
    int CancelledBookings,
    int CheckedIn,
    int UpcomingEvents,
    List<DailyRevenueDto> RevenueByDay,
    List<CategoryRevenueDto> RevenueByCategory,
    List<EventStatsDto> Events);

public record DailyRevenueDto(DateOnly Date, decimal Revenue, int Tickets);

public record CategoryRevenueDto(string Category, decimal Revenue, int Tickets);

public record EventStatsDto(
    int Id,
    string Title,
    DateTime StartsAt,
    int Capacity,
    int Sold,
    int Held,
    int CheckedIn,
    decimal Revenue);

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(int utcOffsetMinutes, CancellationToken ct = default);
}
