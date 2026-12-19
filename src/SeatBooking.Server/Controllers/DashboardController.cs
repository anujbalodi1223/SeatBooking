using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SeatBooking.Application.Dashboard;
using SeatBooking.Domain.Entities;

namespace SeatBooking.Server.Controllers;

[Authorize(Roles = Roles.Admin)]
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get([FromQuery] int utcOffsetMinutes, CancellationToken ct)
    {
        if (utcOffsetMinutes is < -14 * 60 or > 14 * 60)
            return BadRequest("Invalid time zone offset.");

        return Ok(await _dashboardService.GetAsync(utcOffsetMinutes, ct));
    }
}
