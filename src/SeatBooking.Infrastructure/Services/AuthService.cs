using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SeatBooking.Application.Auth;
using SeatBooking.Application.Common;
using SeatBooking.Application.Notifications;
using SeatBooking.Domain.Entities;
using SeatBooking.Infrastructure.Data;
using SeatBooking.Infrastructure.Notifications;

namespace SeatBooking.Infrastructure.Services;

public class AuthService : IAuthService
{
    public static readonly TimeSpan ResetLinkLifetime = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan ResendWait = TimeSpan.FromMinutes(1);

    private readonly AppDbContext _db;
    private readonly ITokenService _tokenService;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IEmailQueue _emails;
    private readonly EmailTemplates _templates;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        AppDbContext db,
        ITokenService tokenService,
        IPasswordHasher<User> passwordHasher,
        IEmailQueue emails,
        EmailTemplates templates,
        ILogger<AuthService> logger)
    {
        _db = db;
        _tokenService = tokenService;
        _passwordHasher = passwordHasher;
        _emails = emails;
        _templates = templates;
        _logger = logger;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLower();

        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("An account with this email already exists.");

        var user = new User
        {
            Name = request.Name.Trim(),
            Email = email,
            Role = Roles.User
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        return CreateResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLower();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null)
            throw new UnauthorizedException("Invalid email or password.");

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            throw new UnauthorizedException("Invalid email or password.");

        return CreateResponse(user);
    }

    // Always looks the same to the caller, so nobody can use it to find out which emails have accounts
    public async Task ForgotPasswordAsync(string email, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLower();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == normalized, ct);

        if (user is null)
        {
            _logger.LogInformation("Password reset asked for unknown email");
            return;
        }

        var now = DateTime.UtcNow;

        // a link was sent less than a minute ago, don't flood the inbox
        if (user.PasswordResetExpiresAt is { } expires && expires - ResetLinkLifetime + ResendWait > now)
            return;

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLower();

        user.PasswordResetTokenHash = Hash(token);
        user.PasswordResetExpiresAt = now.Add(ResetLinkLifetime);
        await _db.SaveChangesAsync(ct);

        _emails.Enqueue(_templates.PasswordReset(user.Name, user.Email, token, ResetLinkLifetime));
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default)
    {
        var hash = Hash(request.Token.Trim());
        var user = await _db.Users.FirstOrDefaultAsync(u => u.PasswordResetTokenHash == hash, ct);

        if (user is null || user.PasswordResetExpiresAt <= DateTime.UtcNow)
            throw new BadRequestException("This reset link is invalid or has expired. Please ask for a new one.");

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);

        // one use only
        user.PasswordResetTokenHash = null;
        user.PasswordResetExpiresAt = null;

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Password reset for user {UserId}", user.Id);
        _emails.Enqueue(_templates.PasswordChanged(user.Name, user.Email));
    }

    public async Task<UserDto?> GetUserAsync(int userId, CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        return user is null ? null : ToDto(user);
    }

    private AuthResponse CreateResponse(User user)
    {
        var (token, expiresAt) = _tokenService.CreateToken(user);
        return new AuthResponse(token, expiresAt, ToDto(user));
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLower();

    private static UserDto ToDto(User user) => new(user.Id, user.Name, user.Email, user.Role);
}
