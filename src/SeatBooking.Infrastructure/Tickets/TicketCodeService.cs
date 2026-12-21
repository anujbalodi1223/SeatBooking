using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using SeatBooking.Application.Tickets;

namespace SeatBooking.Infrastructure.Tickets;

// code = SB.<ref>.<signature>, signature so nobody can make fake qr from a reference
public class TicketCodeService : ITicketCodeService
{
    private const string Prefix = "SB";
    private readonly byte[] _key;

    public TicketCodeService(IConfiguration config)
    {
        var key = config["Tickets:Key"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
            throw new InvalidOperationException("Tickets:Key is missing or shorter than 32 characters. See README.");

        _key = Encoding.UTF8.GetBytes(key);
    }

    public string Create(string bookingReference) => $"{Prefix}.{bookingReference}.{Sign(bookingReference)}";

    public string? Read(string code)
    {
        var parts = code.Split('.');
        if (parts.Length != 3 || parts[0] != Prefix)
            return null;

        var expected = Encoding.ASCII.GetBytes(Sign(parts[1]));
        var actual = Encoding.ASCII.GetBytes(parts[2]);

        return CryptographicOperations.FixedTimeEquals(expected, actual) ? parts[1] : null;
    }

    private string Sign(string reference)
    {
        using var hmac = new HMACSHA256(_key);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(reference));
        return Convert.ToHexString(hash)[..16];
    }
}
