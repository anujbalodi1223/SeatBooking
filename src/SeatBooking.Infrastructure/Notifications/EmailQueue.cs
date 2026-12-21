using System.Threading.Channels;
using SeatBooking.Application.Notifications;

namespace SeatBooking.Infrastructure.Notifications;

// emails go in queue and EmailSenderService sends them, so api doesnt wait for smtp
public class EmailQueue : IEmailQueue
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateUnbounded<EmailMessage>();

    public void Enqueue(EmailMessage message) => _channel.Writer.TryWrite(message);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}
