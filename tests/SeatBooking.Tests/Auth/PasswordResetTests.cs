using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SeatBooking.Application.Auth;
using SeatBooking.Application.Common;
using SeatBooking.Domain.Entities;
using SeatBooking.Infrastructure.Data;
using SeatBooking.Infrastructure.Notifications;
using SeatBooking.Infrastructure.Services;
using SeatBooking.Tests.Fakes;

namespace SeatBooking.Tests.Auth;

public class PasswordResetTests
{
    private readonly AppDbContext _db;
    private readonly FakeEmailQueue _emails = new();
    private readonly AuthService _auth;
    private readonly User _user;

    public PasswordResetTests()
    {
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        var hasher = new PasswordHasher<User>();

        _auth = new AuthService(
            _db,
            new FakeTokenService(),
            hasher,
            _emails,
            new EmailTemplates(Options.Create(new EmailOptions { ClientUrl = "http://test" })),
            NullLogger<AuthService>.Instance);

        _user = new User { Name = "Alice", Email = "alice@test.com" };
        _user.PasswordHash = hasher.HashPassword(_user, "old-password");
        _db.Users.Add(_user);
        _db.SaveChanges();
    }

    // pulls the token out of the link in the email, like a user clicking it
    private string TokenFromEmail()
    {
        var body = _emails.Sent.Last().HtmlBody;
        var start = body.IndexOf("token=", StringComparison.Ordinal) + "token=".Length;
        return body.Substring(start, 64);
    }

    private Task<AuthResponse> Login(string password) =>
        _auth.LoginAsync(new LoginRequest { Email = "alice@test.com", Password = password });

    [Fact]
    public async Task Reset_link_is_emailed_and_only_the_hash_is_stored()
    {
        await _auth.ForgotPasswordAsync("Alice@Test.com ");

        var email = Assert.Single(_emails.Sent);
        Assert.Equal("alice@test.com", email.To);

        var token = TokenFromEmail();
        Assert.NotNull(_user.PasswordResetTokenHash);
        Assert.NotEqual(token, _user.PasswordResetTokenHash);
    }

    [Fact]
    public async Task Unknown_email_sends_nothing_and_does_not_fail()
    {
        await _auth.ForgotPasswordAsync("nobody@test.com");

        Assert.Empty(_emails.Sent);
    }

    [Fact]
    public async Task New_password_works_and_old_one_stops_working()
    {
        await _auth.ForgotPasswordAsync(_user.Email);

        await _auth.ResetPasswordAsync(new ResetPasswordRequest { Token = TokenFromEmail(), NewPassword = "new-password" });

        Assert.NotNull(await Login("new-password"));
        await Assert.ThrowsAsync<UnauthorizedException>(() => Login("old-password"));
    }

    [Fact]
    public async Task Reset_link_works_only_once()
    {
        await _auth.ForgotPasswordAsync(_user.Email);
        var token = TokenFromEmail();

        await _auth.ResetPasswordAsync(new ResetPasswordRequest { Token = token, NewPassword = "new-password" });

        await Assert.ThrowsAsync<BadRequestException>(() =>
            _auth.ResetPasswordAsync(new ResetPasswordRequest { Token = token, NewPassword = "another-one" }));
    }

    [Fact]
    public async Task Expired_link_is_rejected()
    {
        await _auth.ForgotPasswordAsync(_user.Email);
        _user.PasswordResetExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        await _db.SaveChangesAsync();

        await Assert.ThrowsAsync<BadRequestException>(() =>
            _auth.ResetPasswordAsync(new ResetPasswordRequest { Token = TokenFromEmail(), NewPassword = "new-password" }));
    }

    [Fact]
    public async Task Made_up_token_is_rejected()
    {
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _auth.ResetPasswordAsync(new ResetPasswordRequest { Token = new string('a', 64), NewPassword = "new-password" }));
    }

    [Fact]
    public async Task Asking_twice_in_a_row_sends_only_one_email()
    {
        await _auth.ForgotPasswordAsync(_user.Email);
        await _auth.ForgotPasswordAsync(_user.Email);

        Assert.Single(_emails.Sent);
    }

    [Fact]
    public async Task User_is_told_when_the_password_was_changed()
    {
        await _auth.ForgotPasswordAsync(_user.Email);
        await _auth.ResetPasswordAsync(new ResetPasswordRequest { Token = TokenFromEmail(), NewPassword = "new-password" });

        Assert.Equal(2, _emails.Sent.Count);
        Assert.Contains("changed", _emails.Sent.Last().Subject);
    }
}
