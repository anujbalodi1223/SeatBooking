namespace SeatBooking.Application.Tickets;

public interface ITicketCodeService
{
    string Create(string bookingReference);

    // returns the booking reference, or null if the code was not issued by us
    string? Read(string code);
}
