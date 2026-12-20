using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SeatBooking.Application.Bookings;
using SeatBooking.Server.Auth;

namespace SeatBooking.Server.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    // step 1: hold the seats for 10 minutes
    [HttpPost]
    public async Task<ActionResult<BookingDto>> Hold(CreateBookingRequest request, CancellationToken ct)
    {
        var booking = await _bookingService.HoldSeatsAsync(User.GetUserId(), request, ct);
        return CreatedAtAction(nameof(GetByReference), new { reference = booking.Reference }, booking);
    }

    // step 2: create the payment (Razorpay order, or demo mode when no keys are set)
    [HttpPost("{reference}/payment")]
    public async Task<ActionResult<PaymentOrderDto>> CreatePayment(string reference, CancellationToken ct)
    {
        return Ok(await _bookingService.CreatePaymentOrderAsync(reference, User.GetUserId(), ct));
    }

    // step 3: confirm after the payment succeeded
    [HttpPost("{reference}/confirm")]
    public async Task<ActionResult<BookingDto>> Confirm(string reference, ConfirmPaymentRequest request, CancellationToken ct)
    {
        return Ok(await _bookingService.ConfirmAsync(reference, User.GetUserId(), request, ct));
    }

    // fallback when the payment went through but the browser didn't get to call confirm
    [HttpPost("{reference}/sync-payment")]
    public async Task<ActionResult<BookingDto>> SyncPayment(string reference, CancellationToken ct)
    {
        return Ok(await _bookingService.SyncPaymentAsync(reference, User.GetUserId(), ct));
    }

    [HttpDelete("{reference}/hold")]
    public async Task<IActionResult> ReleaseHold(string reference, CancellationToken ct)
    {
        await _bookingService.ReleaseHoldAsync(reference, User.GetUserId(), ct);
        return NoContent();
    }

    [HttpGet("{reference}")]
    public async Task<ActionResult<BookingDto>> GetByReference(string reference, CancellationToken ct)
    {
        var booking = await _bookingService.GetByReferenceAsync(reference, User.GetUserId(), User.IsAdmin(), ct);
        return booking is null ? NotFound() : Ok(booking);
    }

    [HttpGet("mine")]
    public async Task<ActionResult<List<BookingDto>>> GetMine(CancellationToken ct)
    {
        return Ok(await _bookingService.GetForUserAsync(User.GetUserId(), ct));
    }

    [HttpPost("{reference}/cancel")]
    public async Task<ActionResult<BookingDto>> Cancel(string reference, CancellationToken ct)
    {
        return Ok(await _bookingService.CancelAsync(reference, User.GetUserId(), User.IsAdmin(), ct));
    }
}
