using Microsoft.Extensions.Configuration;
using SeatBooking.Infrastructure.Tickets;

namespace SeatBooking.Tests;

public class TicketCodeServiceTests
{
    private static TicketCodeService Create(string? key)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Tickets:Key"] = key })
            .Build();

        return new TicketCodeService(config);
    }

    private readonly TicketCodeService _tickets = Create("test-ticket-key-that-is-long-enough-123");

    [Fact]
    public void Code_can_be_read_back_to_the_booking_reference()
    {
        var code = _tickets.Create("BK-ABC123");

        Assert.StartsWith("SB.BK-ABC123.", code);
        Assert.Equal("BK-ABC123", _tickets.Read(code));
    }

    [Theory]
    [InlineData("BK-ABC123")]
    [InlineData("SB.BK-ABC123")]
    [InlineData("XX.BK-ABC123.abcdef")]
    [InlineData("")]
    public void Invalid_codes_return_null(string code)
    {
        Assert.Null(_tickets.Read(code));
    }

    [Fact]
    public void Changing_the_reference_breaks_the_signature()
    {
        var code = _tickets.Create("BK-ABC123");
        var tampered = code.Replace("BK-ABC123", "BK-ABC124");

        Assert.Null(_tickets.Read(tampered));
    }

    [Fact]
    public void Code_from_another_key_is_rejected()
    {
        var other = Create("another-key-that-is-also-long-enough-456");

        Assert.Null(_tickets.Read(other.Create("BK-ABC123")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("too-short")]
    public void Missing_or_short_key_fails_at_startup(string? key)
    {
        Assert.Throws<InvalidOperationException>(() => Create(key));
    }
}
