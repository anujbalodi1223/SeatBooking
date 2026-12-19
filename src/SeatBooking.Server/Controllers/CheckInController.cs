using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SeatBooking.Application.Bookings;
using SeatBooking.Domain.Entities;

namespace SeatBooking.Server.Controllers;

[Authorize(Roles = Roles.Admin)]
[ApiController]
[Route("api/checkin")]
public class CheckInController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public CheckInController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpPost]
    public async Task<ActionResult<CheckInResultDto>> CheckIn(CheckInRequest request, CancellationToken ct)
    {
        return Ok(await _bookingService.CheckInAsync(request.Code, ct));
    }
}
