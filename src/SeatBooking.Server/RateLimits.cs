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

            // 5 requests per IP in 15 min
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
