using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SeatBooking.Application.Auth;
using SeatBooking.Application.Bookings;
using SeatBooking.Application.Common;
using SeatBooking.Application.Dashboard;
using SeatBooking.Application.Events;
using SeatBooking.Application.Notifications;
using SeatBooking.Application.Payments;
using SeatBooking.Application.Tickets;
using SeatBooking.Domain.Entities;
using SeatBooking.Infrastructure.BackgroundJobs;
using SeatBooking.Infrastructure.Data;
using SeatBooking.Infrastructure.Notifications;
using SeatBooking.Infrastructure.Payments;
using SeatBooking.Infrastructure.Services;
using SeatBooking.Infrastructure.Storage;
using SeatBooking.Infrastructure.Tickets;

namespace SeatBooking.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is missing.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddSingleton<IImageStorage, LocalImageStorage>();
        services.AddSingleton<ITicketCodeService, TicketCodeService>();

        services.Configure<RazorpayOptions>(config.GetSection(RazorpayOptions.SectionName));
        services.AddHttpClient<IPaymentGateway, RazorpayGateway>();

        services.Configure<EmailOptions>(config.GetSection(EmailOptions.SectionName));
        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailQueue>(sp => sp.GetRequiredService<EmailQueue>());
        services.AddSingleton<EmailTemplates>();
        services.AddHostedService<EmailSenderService>();

        services.AddHostedService<HoldCleanupService>();

        return services;
    }
}
