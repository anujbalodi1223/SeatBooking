namespace SeatBooking.Application.Tickets;

public interface ITicketCodeService
{
    string Create(string bookingReference);

    string? Read(string code);
}
