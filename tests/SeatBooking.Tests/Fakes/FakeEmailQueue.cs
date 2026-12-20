using SeatBooking.Application.Notifications;

namespace SeatBooking.Tests.Fakes;

public class FakeEmailQueue : IEmailQueue
{
    public List<EmailMessage> Sent { get; } = new();

    public void Enqueue(EmailMessage message) => Sent.Add(message);
}
