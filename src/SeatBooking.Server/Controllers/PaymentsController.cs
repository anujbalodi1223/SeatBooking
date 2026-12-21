using Microsoft.AspNetCore.Mvc;
using SeatBooking.Application.Payments;

namespace SeatBooking.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentGateway _payments;

    public PaymentsController(IPaymentGateway payments)
    {
        _payments = payments;
    }

    [HttpGet("mode")]
    public ActionResult<object> GetMode() => Ok(new { mode = _payments.IsEnabled ? "razorpay" : "demo" });
}
