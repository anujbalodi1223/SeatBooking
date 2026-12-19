namespace SeatBooking.Application.Common;

public interface IImageStorage
{
    Task<string> SaveEventImageAsync(Stream content, string fileName, long length, CancellationToken ct = default);
    void DeleteEventImage(string url);
}
