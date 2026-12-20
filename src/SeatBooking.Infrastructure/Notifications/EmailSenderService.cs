using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SeatBooking.Infrastructure.Notifications;

public class EmailSenderService : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly EmailOptions _options;
    private readonly ILogger<EmailSenderService> _logger;

    public EmailSenderService(EmailQueue queue, IOptions<EmailOptions> options, ILogger<EmailSenderService> logger)
    {
        _queue = queue;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var message = new MailMessage
                {
                    From = new MailAddress(_options.From, _options.FromName),
                    Subject = email.Subject,
                    Body = email.HtmlBody,
                    IsBodyHtml = true
                };
                message.To.Add(email.To);

                if (!string.IsNullOrWhiteSpace(_options.ReplyTo))
                    message.ReplyToList.Add(_options.ReplyTo);

                using var client = CreateClient();
                await client.SendMailAsync(message, stoppingToken);

                _logger.LogInformation("Email '{Subject}' sent to {To}", email.Subject, email.To);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Could not send email '{Subject}' to {To}", email.Subject, email.To);
            }
        }
    }

    private SmtpClient CreateClient()
    {
        if (string.IsNullOrWhiteSpace(_options.Host))
        {
            var folder = Path.GetFullPath(_options.PickupFolder);
            Directory.CreateDirectory(folder);

            return new SmtpClient
            {
                DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                PickupDirectoryLocation = folder
            };
        }

        return new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(_options.UserName, _options.Password)
        };
    }
}
