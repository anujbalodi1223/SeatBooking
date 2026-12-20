using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SeatBooking.Application.Bookings;
using SeatBooking.Application.Common;
using SeatBooking.Application.Notifications;
using SeatBooking.Application.Payments;
using SeatBooking.Application.Tickets;
using SeatBooking.Domain.Entities;
using SeatBooking.Domain.Enums;
using SeatBooking.Infrastructure.Data;
using SeatBooking.Infrastructure.Notifications;

namespace SeatBooking.Infrastructure.Services;

public class BookingService : IBookingService
{
    public static readonly TimeSpan HoldDuration = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan CancelBefore = TimeSpan.FromHours(2);

    private readonly AppDbContext _db;
    private readonly IPaymentGateway _payments;
    private readonly ITicketCodeService _ticketCodes;
    private readonly IEmailQueue _emails;
    private readonly EmailTemplates _templates;
    private readonly ILogger<BookingService> _logger;

    public BookingService(
        AppDbContext db,
        IPaymentGateway payments,
        ITicketCodeService ticketCodes,
        IEmailQueue emails,
        EmailTemplates templates,
        ILogger<BookingService> logger)
    {
        _db = db;
        _payments = payments;
        _ticketCodes = ticketCodes;
        _emails = emails;
        _templates = templates;
        _logger = logger;
    }

    public async Task<BookingDto> HoldSeatsAsync(int userId, CreateBookingRequest request, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new UnauthorizedException("Your account no longer exists. Please log in again.");

        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == request.EventId, ct)
            ?? throw new NotFoundException("Event not found.");

        if (ev.StartsAt <= now)
            throw new BadRequestException("This event has already started.");

        var seatIds = request.SeatIds.Distinct().ToList();

        // free up holds that are in the way: this user's earlier hold for the event
        // (they went back and picked again) and expired holds on the requested seats
        var holdsToRemove = await _db.Bookings
            .Include(b => b.Seats)
            .Where(b => b.EventId == ev.Id && b.Status == BookingStatus.Pending)
            .Where(b => b.UserId == userId || (b.HoldExpiresAt <= now && b.Seats.Any(s => seatIds.Contains(s.Id))))
            .ToListAsync(ct);

        foreach (var hold in holdsToRemove)
            RemoveHold(hold);

        var seats = await _db.Seats
            .Include(s => s.Category)
            .Where(s => s.EventId == ev.Id && seatIds.Contains(s.Id))
            .ToListAsync(ct);

        if (seats.Count != seatIds.Count)
            throw new BadRequestException("One or more seats don't belong to this event.");

        var taken = seats.Where(s => s.Status != SeatStatus.Available).Select(s => s.Label).ToList();
        if (taken.Count > 0)
            throw new ConflictException($"Already taken: {string.Join(", ", taken)}");

        var ordered = seats.OrderBy(s => s.Row).ThenBy(s => s.Number).ToList();

        var booking = new Booking
        {
            Reference = "BK-" + Guid.NewGuid().ToString("N")[..6].ToUpper(),
            EventId = ev.Id,
            UserId = user.Id,
            Status = BookingStatus.Pending,
            HoldExpiresAt = now.Add(HoldDuration),
            TotalAmount = seats.Sum(s => s.Category!.Price),
            SeatLabels = string.Join(", ", ordered.Select(s => s.Label))
        };

        foreach (var seat in seats)
        {
            seat.Status = SeatStatus.Held;
            seat.Booking = booking;
        }

        _db.Bookings.Add(booking);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // RowVersion changed, someone grabbed one of these seats after we read them
            _logger.LogWarning("Seat conflict while holding seats for event {EventId}", ev.Id);
            throw new ConflictException("Some of these seats were just taken by someone else. Please pick again.");
        }

        return ToDto(booking, ev, user);
    }

    public async Task<PaymentOrderDto> CreatePaymentOrderAsync(string reference, int userId, CancellationToken ct = default)
    {
        var booking = await LoadOwnBookingAsync(reference, userId, ct);
        EnsureHoldIsActive(booking);

        var description = $"{booking.Event!.Title} - {booking.SeatLabels}";
        var amountInPaise = (long)(booking.TotalAmount * 100);

        if (!_payments.IsEnabled)
        {
            return new PaymentOrderDto("demo", null, null, amountInPaise, "INR",
                booking.User!.Name, booking.User.Email, description);
        }

        if (booking.PaymentOrderId is null)
        {
            var order = await _payments.CreateOrderAsync(amountInPaise, booking.Reference, ct);
            booking.PaymentOrderId = order.OrderId;
            await _db.SaveChangesAsync(ct);
        }

        return new PaymentOrderDto("razorpay", _payments.KeyId, booking.PaymentOrderId, amountInPaise, "INR",
            booking.User!.Name, booking.User.Email, description);
    }

    public async Task<BookingDto> ConfirmAsync(string reference, int userId, ConfirmPaymentRequest request, CancellationToken ct = default)
    {
        var booking = await LoadOwnBookingAsync(reference, userId, ct);

        if (booking.Status == BookingStatus.Confirmed)
            return ToDto(booking, booking.Event!, booking.User!);

        if (booking.Status != BookingStatus.Pending)
            throw new ConflictException("This booking can't be paid for anymore.");

        if (_payments.IsEnabled)
        {
            await VerifyRazorpayPaymentAsync(booking, request, ct);

            booking.PaymentProvider = "Razorpay";
            booking.PaymentOrderId = request.RazorpayOrderId;
            booking.PaymentId = request.RazorpayPaymentId;
        }
        else
        {
            booking.PaymentProvider = "Demo";
        }

        return await MarkConfirmedAsync(booking, ct);
    }

    public async Task<BookingDto> SyncPaymentAsync(string reference, int userId, CancellationToken ct = default)
    {
        var booking = await LoadOwnBookingAsync(reference, userId, ct);

        if (booking.Status != BookingStatus.Pending || !_payments.IsEnabled || booking.PaymentOrderId is null)
            return ToDto(booking, booking.Event!, booking.User!);

        var paymentId = await _payments.FindSuccessfulPaymentAsync(booking.PaymentOrderId, ct);
        if (paymentId is null)
            return ToDto(booking, booking.Event!, booking.User!);

        _logger.LogInformation("Found payment {PaymentId} for {Reference} through Razorpay", paymentId, booking.Reference);

        booking.PaymentProvider = "Razorpay";
        booking.PaymentId = paymentId;

        return await MarkConfirmedAsync(booking, ct);
    }

    private async Task<BookingDto> MarkConfirmedAsync(Booking booking, CancellationToken ct)
    {
        if (booking.IsHoldExpired(DateTime.UtcNow))
        {
            if (booking.PaymentId is not null)
                await _payments.RefundAsync(booking.PaymentId, (long)(booking.TotalAmount * 100), ct);

            throw new ConflictException("Your 10 minute hold ran out before the payment finished. Any amount paid will be refunded.");
        }

        booking.Status = BookingStatus.Confirmed;
        booking.ConfirmedAt = DateTime.UtcNow;
        booking.HoldExpiresAt = null;

        foreach (var seat in booking.Seats)
            seat.Status = SeatStatus.Booked;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // the same payment was confirmed by another request at the same moment
            _db.ChangeTracker.Clear();
            var current = await BookingsWithDetails().AsNoTracking().FirstAsync(b => b.Id == booking.Id, ct);
            if (current.Status == BookingStatus.Confirmed)
                return ToDto(current, current.Event!, current.User!);

            throw new ConflictException("Your hold expired while confirming. Please pick your seats again.");
        }

        var dto = ToDto(booking, booking.Event!, booking.User!);
        _emails.Enqueue(_templates.BookingConfirmed(dto));

        return dto;
    }

    private async Task VerifyRazorpayPaymentAsync(Booking booking, ConfirmPaymentRequest request, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(request.RazorpayOrderId)
            || string.IsNullOrEmpty(request.RazorpayPaymentId)
            || string.IsNullOrEmpty(request.RazorpaySignature))
        {
            _logger.LogWarning("Payment for {Reference} is missing Razorpay fields", booking.Reference);
            throw new BadRequestException("Payment could not be verified.");
        }

        if (!_payments.IsValidSignature(request.RazorpayOrderId, request.RazorpayPaymentId, request.RazorpaySignature))
        {
            _logger.LogWarning("Invalid Razorpay signature for {Reference}. Check Razorpay:KeySecret", booking.Reference);
            throw new BadRequestException("Payment could not be verified.");
        }

        // the signature proves Razorpay took the payment for that order,
        // now make sure the order was created for this booking and amount
        if (request.RazorpayOrderId != booking.PaymentOrderId)
        {
            var order = await _payments.GetOrderAsync(request.RazorpayOrderId, ct);
            var amountInPaise = (long)(booking.TotalAmount * 100);

            if (order is null || order.Receipt != booking.Reference || order.AmountInPaise != amountInPaise)
            {
                _logger.LogWarning("Razorpay order {OrderId} does not belong to booking {Reference}", request.RazorpayOrderId, booking.Reference);
                throw new BadRequestException("Payment could not be verified.");
            }
        }
    }

    public async Task ReleaseHoldAsync(string reference, int userId, CancellationToken ct = default)
    {
        var booking = await LoadOwnBookingAsync(reference, userId, ct);

        if (booking.Status != BookingStatus.Pending)
            throw new ConflictException("Only a booking waiting for payment can be released.");

        RemoveHold(booking);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<BookingDto?> GetByReferenceAsync(string reference, int userId, bool isAdmin, CancellationToken ct = default)
    {
        var booking = await BookingsWithDetails()
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Reference == reference && (isAdmin || b.UserId == userId), ct);

        // other user's booking -> 404, not 403
        if (booking is null || booking.IsHoldExpired(DateTime.UtcNow))
            return null;

        return ToDto(booking, booking.Event!, booking.User!);
    }

    public async Task<List<BookingDto>> GetForUserAsync(int userId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var bookings = await BookingsWithDetails()
            .AsNoTracking()
            .Where(b => b.UserId == userId)
            .Where(b => b.Status != BookingStatus.Pending || b.HoldExpiresAt > now)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(ct);

        return bookings.Select(b => ToDto(b, b.Event!, b.User!)).ToList();
    }

    public async Task<BookingDto> CancelAsync(string reference, int userId, bool isAdmin, CancellationToken ct = default)
    {
        var booking = await BookingsWithDetails()
            .Include(b => b.Seats)
            .FirstOrDefaultAsync(b => b.Reference == reference && (isAdmin || b.UserId == userId), ct)
            ?? throw new NotFoundException("Booking not found.");

        if (booking.Status == BookingStatus.Cancelled)
            throw new ConflictException("This booking is already cancelled.");

        if (booking.Status != BookingStatus.Confirmed)
            throw new ConflictException("This booking isn't paid yet. Release the hold instead.");

        if (!CanCancel(booking, booking.Event!))
            throw new BadRequestException($"Bookings can only be cancelled up to {CancelBefore.TotalHours} hours before the event.");

        foreach (var seat in booking.Seats.ToList())
            seat.Release();

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("This booking was changed at the same time. Please refresh and try again.");
        }

        if (booking.PaymentProvider == "Razorpay" && booking.PaymentId is not null)
        {
            try
            {
                booking.RefundId = await _payments.RefundAsync(booking.PaymentId, (long)(booking.TotalAmount * 100), ct);
                await _db.SaveChangesAsync(ct);
            }
            catch (Exception ex)
            {
                // the cancel itself went through, the refund can be retried from the Razorpay dashboard
                _logger.LogError(ex, "Refund failed for booking {Reference}", booking.Reference);
            }
        }

        _logger.LogInformation("Booking {Reference} cancelled", booking.Reference);

        var dto = ToDto(booking, booking.Event!, booking.User!);
        _emails.Enqueue(_templates.BookingCancelled(dto));

        return dto;
    }

    public async Task<CheckInResultDto> CheckInAsync(string code, CancellationToken ct = default)
    {
        var reference = _ticketCodes.Read(code.Trim())
            ?? throw new BadRequestException("This is not a valid SeatBooking ticket.");

        var booking = await BookingsWithDetails()
            .FirstOrDefaultAsync(b => b.Reference == reference, ct)
            ?? throw new NotFoundException("Ticket not found.");

        if (booking.Status == BookingStatus.Cancelled)
            throw new ConflictException($"Ticket {booking.Reference} was cancelled.");

        if (booking.Status != BookingStatus.Confirmed)
            throw new ConflictException($"Ticket {booking.Reference} was never paid for.");

        if (booking.CheckedInAt is not null)
            return new CheckInResultDto(true, ToDto(booking, booking.Event!, booking.User!));

        booking.CheckedInAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return new CheckInResultDto(false, ToDto(booking, booking.Event!, booking.User!));
    }

    public async Task<int> ReleaseExpiredHoldsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var expired = await _db.Bookings
            .Include(b => b.Seats)
            .Where(b => b.Status == BookingStatus.Pending && b.HoldExpiresAt <= now)
            .ToListAsync(ct);

        var released = 0;

        foreach (var booking in expired)
        {
            if (_payments.IsEnabled && booking.PaymentOrderId is not null)
            {
                try
                {
                    var paymentId = await _payments.FindSuccessfulPaymentAsync(booking.PaymentOrderId, ct);
                    if (paymentId is not null)
                    {
                        // paid, but the browser never confirmed it: refund instead of keeping the money
                        _logger.LogWarning("Hold {Reference} expired after payment {PaymentId}, refunding", booking.Reference, paymentId);
                        await _payments.RefundAsync(paymentId, (long)(booking.TotalAmount * 100), ct);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Razorpay not reachable, keep the hold and try again on the next run
                    _logger.LogError(ex, "Could not check payment for expired hold {Reference}", booking.Reference);
                    continue;
                }
            }

            RemoveHold(booking);

            try
            {
                await _db.SaveChangesAsync(ct);
                released++;
            }
            catch (DbUpdateConcurrencyException)
            {
                // paid at the last second, leave it alone
                foreach (var entry in _db.ChangeTracker.Entries().Where(e => e.State != EntityState.Unchanged).ToList())
                    entry.State = EntityState.Detached;
            }
        }

        return released;
    }

    private void RemoveHold(Booking booking)
    {
        foreach (var seat in booking.Seats.ToList())
            seat.Release();

        _db.Bookings.Remove(booking);
    }

    private async Task<Booking> LoadOwnBookingAsync(string reference, int userId, CancellationToken ct)
    {
        return await BookingsWithDetails()
            .Include(b => b.Seats)
            .FirstOrDefaultAsync(b => b.Reference == reference && b.UserId == userId, ct)
            ?? throw new NotFoundException("Booking not found. Your hold may have expired.");
    }

    private static void EnsureHoldIsActive(Booking booking)
    {
        if (booking.Status != BookingStatus.Pending)
            throw new ConflictException("This booking is not waiting for payment.");

        if (booking.IsHoldExpired(DateTime.UtcNow))
            throw new ConflictException("Your 10 minute hold has expired. Please pick your seats again.");
    }

    private IQueryable<Booking> BookingsWithDetails() =>
        _db.Bookings
            .Include(b => b.Event)
            .Include(b => b.User);

    private static bool CanCancel(Booking b, Event ev) =>
        b.Status == BookingStatus.Confirmed && ev.StartsAt - DateTime.UtcNow > CancelBefore;

    private BookingDto ToDto(Booking b, Event ev, User user)
    {
        var seats = b.SeatLabels.Split(", ", StringSplitOptions.RemoveEmptyEntries).ToList();
        var ticketCode = b.Status == BookingStatus.Confirmed ? _ticketCodes.Create(b.Reference) : null;

        return new BookingDto(
            b.Id, b.Reference, ev.Id, ev.Title, ev.Venue, ev.StartsAt, ev.ImageUrl,
            user.Name, user.Email, seats, b.TotalAmount,
            b.Status.ToString(), CanCancel(b, ev),
            b.CreatedAt, b.HoldExpiresAt, b.ConfirmedAt, b.CancelledAt, b.CheckedInAt,
            b.PaymentProvider, ticketCode);
    }
}
