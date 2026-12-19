using System.Threading.Channels;
using SeatBooking.Application.Notifications;

namespace SeatBooking.Infrastructure.Notifications;

// Requests just drop emails in here and return. EmailSenderService sends them in the background,
// so a slow SMTP server never slows down booking.
public class EmailQueue : IEmailQueue
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateUnbounded<EmailMessage>();

    public void Enqueue(EmailMessage message) => _channel.Writer.TryWrite(message);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}
