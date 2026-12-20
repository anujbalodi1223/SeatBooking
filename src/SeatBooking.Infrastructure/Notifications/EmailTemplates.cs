using System.Net;
using Microsoft.Extensions.Options;
using SeatBooking.Application.Bookings;
using SeatBooking.Application.Notifications;

namespace SeatBooking.Infrastructure.Notifications;

public class EmailTemplates
{
    private readonly EmailOptions _options;
    private readonly TimeZoneInfo _timeZone;

    public EmailTemplates(IOptions<EmailOptions> options)
    {
        _options = options.Value;
        _timeZone = TimeZoneInfo.TryFindSystemTimeZoneById(_options.TimeZone, out var tz) ? tz : TimeZoneInfo.Utc;
    }

    public EmailMessage BookingConfirmed(BookingDto b)
    {
        var body = Layout($"""
            <h2 style="margin:0 0 8px">You're going to {E(b.EventTitle)}!</h2>
            <p style="color:#6b7280;margin:0 0 20px">Hi {E(b.CustomerName)}, your booking is confirmed.</p>
            {Details(b, "Paid")}
            {Button($"{_options.ClientUrl}/bookings/{b.Reference}", "Open your ticket")}
            <p style="color:#6b7280;font-size:13px;margin:0">Show the QR code on your ticket at the entry.
              Free cancellation up to 2 hours before the event.</p>
            """);

        return new EmailMessage(b.CustomerEmail, $"Booking confirmed: {b.EventTitle} ({b.Reference})", body);
    }

    public EmailMessage BookingCancelled(BookingDto b)
    {
        var refundLine = b.PaymentProvider == "Razorpay"
            ? "Your refund has been started and usually reaches your account in 5-7 working days."
            : "";

        var body = Layout($"""
            <h2 style="margin:0 0 8px">Booking cancelled</h2>
            <p style="color:#6b7280;margin:0 0 20px">Hi {E(b.CustomerName)}, your booking for {E(b.EventTitle)} has been cancelled. {refundLine}</p>
            {Details(b, "Amount")}
            """);

        return new EmailMessage(b.CustomerEmail, $"Booking cancelled: {b.EventTitle} ({b.Reference})", body);
    }

    public EmailMessage PasswordReset(string name, string email, string token, TimeSpan validFor)
    {
        var body = Layout($"""
            <h2 style="margin:0 0 8px">Reset your password</h2>
            <p style="color:#6b7280;margin:0 0 4px">Hi {E(name)}, we got a request to reset the password for your SeatBooking account.</p>
            {Button($"{_options.ClientUrl}/reset-password?token={token}", "Choose a new password")}
            <p style="color:#6b7280;font-size:13px;margin:0">This link works once and expires in {validFor.TotalMinutes:0} minutes.
              If you didn't ask for this, you can ignore this email. Your password stays the same.</p>
            """);

        return new EmailMessage(email, "Reset your SeatBooking password", body);
    }

    public EmailMessage PasswordChanged(string name, string email)
    {
        var body = Layout($"""
            <h2 style="margin:0 0 8px">Your password was changed</h2>
            <p style="color:#6b7280;margin:0 0 4px">Hi {E(name)}, the password for your SeatBooking account was just changed.</p>
            {Button($"{_options.ClientUrl}/login", "Log in")}
            <p style="color:#6b7280;font-size:13px;margin:0">If this wasn't you, reset your password again right away.</p>
            """);

        return new EmailMessage(email, "Your SeatBooking password was changed", body);
    }

    // a full width block link fits any card width, an inline link with padding overflows when the text wraps
    private static string Button(string url, string text) => $"""
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:24px 0">
          <tr>
            <td align="center" style="border-radius:10px;background:#6d28d9">
              <a href="{url}" target="_blank"
                 style="display:block;padding:14px 16px;color:#ffffff;font-size:15px;font-weight:600;text-decoration:none;border-radius:10px">
                {text}
              </a>
            </td>
          </tr>
        </table>
        """;

    private string Details(BookingDto b, string amountLabel)
    {
        var when = TimeZoneInfo.ConvertTimeFromUtc(b.EventStartsAt, _timeZone).ToString("ddd, d MMM yyyy, h:mm tt");

        return $"""
            <table style="width:100%;border-collapse:collapse;font-size:14px">
              {Row("Event", E(b.EventTitle))}
              {Row("When", when)}
              {Row("Venue", E(b.Venue))}
              {Row("Seats", string.Join(", ", b.Seats))}
              {Row(amountLabel, $"₹{b.TotalAmount:N0}")}
              {Row("Reference", b.Reference)}
            </table>
            """;
    }

    private static string Row(string label, string value) =>
        $"""<tr><td style="padding:8px 0;color:#6b7280;border-bottom:1px solid #eee">{label}</td><td style="padding:8px 0;text-align:right;font-weight:600;border-bottom:1px solid #eee">{value}</td></tr>""";

    private static string Layout(string content) => $"""
        <div style="background:#f6f5fb;padding:24px 12px;font-family:Segoe UI,Arial,sans-serif;color:#1f2937">
          <div style="max-width:520px;margin:0 auto;background:#ffffff;border-radius:14px;padding:28px 24px;box-sizing:border-box">
            <div style="font-weight:700;color:#6d28d9;margin-bottom:18px">🎟 SeatBooking</div>
            {content}
          </div>
          <p style="max-width:520px;margin:14px auto 0;text-align:center;color:#9ca3af;font-size:12px">
            This is an automated email from SeatBooking, please don't reply to it.
          </p>
        </div>
        """;

    private static string E(string text) => WebUtility.HtmlEncode(text);
}
