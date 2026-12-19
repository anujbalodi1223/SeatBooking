namespace SeatBooking.Application.Events;

public interface IEventService
{
    Task<List<EventSummaryDto>> GetUpcomingAsync(CancellationToken ct = default);
    Task<EventDetailsDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<EventDetailsDto> CreateAsync(CreateEventRequest request, CancellationToken ct = default);
    Task<EventDetailsDto> UpdateAsync(int id, UpdateEventRequest request, CancellationToken ct = default);
}
