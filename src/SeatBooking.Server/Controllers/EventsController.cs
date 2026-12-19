using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SeatBooking.Application.Common;
using SeatBooking.Application.Events;
using SeatBooking.Domain.Entities;

namespace SeatBooking.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;
    private readonly IImageStorage _imageStorage;

    public EventsController(IEventService eventService, IImageStorage imageStorage)
    {
        _eventService = eventService;
        _imageStorage = imageStorage;
    }

    [HttpGet]
    public async Task<ActionResult<List<EventSummaryDto>>> GetUpcoming(CancellationToken ct)
    {
        var events = await _eventService.GetUpcomingAsync(ct);
        return Ok(events);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EventDetailsDto>> GetById(int id, CancellationToken ct)
    {
        var ev = await _eventService.GetByIdAsync(id, ct);

        if (ev is null)
            return NotFound();

        return Ok(ev);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    public async Task<ActionResult<EventDetailsDto>> Create(CreateEventRequest request, CancellationToken ct)
    {
        if (request.StartsAt <= DateTime.UtcNow)
            return BadRequest("Event date must be in the future.");

        if (!IsAllowedImageUrl(request.ImageUrl))
            return BadRequest("Image must be uploaded through /api/events/images or be an https link.");

        var created = await _eventService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<EventDetailsDto>> Update(int id, UpdateEventRequest request, CancellationToken ct)
    {
        if (request.StartsAt <= DateTime.UtcNow)
            return BadRequest("Event date must be in the future.");

        if (!IsAllowedImageUrl(request.ImageUrl))
            return BadRequest("Image must be uploaded through /api/events/images or be an https link.");

        return Ok(await _eventService.UpdateAsync(id, request, ct));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("images")]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<ActionResult<ImageUploadResult>> UploadImage(IFormFile file, CancellationToken ct)
    {
        if (!file.ContentType.StartsWith("image/"))
            return BadRequest("Please upload an image file.");

        await using var stream = file.OpenReadStream();
        var url = await _imageStorage.SaveEventImageAsync(stream, file.FileName, file.Length, ct);

        return Ok(new ImageUploadResult(url));
    }

    private static bool IsAllowedImageUrl(string? url) =>
        string.IsNullOrWhiteSpace(url)
        || url.StartsWith("/uploads/events/")
        || (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps);
}
