namespace SeatBooking.Infrastructure.Notifications;

public class EmailOptions
{
    public const string SectionName = "Email";

    // leave Host empty to save emails as .eml files in PickupFolder instead of sending them
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string From { get; set; } = "no-reply@seatbooking.dev";
    public string FromName { get; set; } = "SeatBooking";

    // where replies go; empty means replies go to From
    public string ReplyTo { get; set; } = string.Empty;
    public string PickupFolder { get; set; } = "emails";

    public string ClientUrl { get; set; } = "http://localhost:5173";
    public string TimeZone { get; set; } = "Asia/Kolkata";
}
