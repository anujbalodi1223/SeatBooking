namespace SeatBooking.Infrastructure.Notifications;

public class EmailOptions
{
    public const string SectionName = "Email";

    // no Host = emails saved as .eml files, for local testing
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string From { get; set; } = "no-reply@seatbooking.dev";
    public string FromName { get; set; } = "SeatBooking";

    public string ReplyTo { get; set; } = string.Empty;
    public string PickupFolder { get; set; } = "emails";

    public string ClientUrl { get; set; } = "http://localhost:5173";
    public string TimeZone { get; set; } = "Asia/Kolkata";
}
