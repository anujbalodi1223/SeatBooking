using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace SeatBooking.Server;

public static class RateLimits
{
    public const string PasswordReset = "password-reset";

    public static IServiceCollection AddAppRateLimits(this IServiceCollection services)
    {
        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // 5 tries per IP every 15 minutes, enough for a real user, stops scripts guessing tokens or spamming emails
            options.AddPolicy(PasswordReset, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(15)
                    }));
        });
    }
}
