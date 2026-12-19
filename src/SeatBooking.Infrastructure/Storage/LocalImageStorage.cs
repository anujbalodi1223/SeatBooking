using Microsoft.AspNetCore.Hosting;
using SeatBooking.Application.Common;

namespace SeatBooking.Infrastructure.Storage;

public class LocalImageStorage : IImageStorage
{
    public const long MaxBytes = 2 * 1024 * 1024;

    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    private readonly string _eventsFolder;

    public LocalImageStorage(IWebHostEnvironment env)
    {
        _eventsFolder = Path.Combine(env.ContentRootPath, "uploads", "events");
    }

    public async Task<string> SaveEventImageAsync(Stream content, string fileName, long length, CancellationToken ct = default)
    {
        if (length == 0)
            throw new BadRequestException("The image is empty.");

        if (length > MaxBytes)
            throw new BadRequestException("Image must be 2 MB or smaller.");

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            throw new BadRequestException("Only JPG, PNG or WEBP images are allowed.");

        Directory.CreateDirectory(_eventsFolder);

        var newName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_eventsFolder, newName);

        await using (var file = File.Create(fullPath))
        {
            await content.CopyToAsync(file, ct);
        }

        return $"/uploads/events/{newName}";
    }

    public void DeleteEventImage(string url)
    {
        if (!url.StartsWith("/uploads/events/"))
            return;

        var path = Path.Combine(_eventsFolder, Path.GetFileName(url));
        if (File.Exists(path))
            File.Delete(path);
    }
}
