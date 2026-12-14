using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using Microsoft.AspNetCore.RateLimiting;
using Oel.Api.Context;
using Oel.Api.Services;

namespace Oel.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class PhotoController(OelContext db, PhotoProcessor processor, ILogger<PhotoController> logger) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("photo-upload")]
    [RequestSizeLimit(PhotoProcessor.MaxSize + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = PhotoProcessor.MaxSize + 64 * 1024)]
    public async Task<IActionResult> Post(IFormFile photo, CancellationToken cancellationToken)
    {
        if (photo.Length is 0 or > PhotoProcessor.MaxSize)
            return Problem(statusCode: 400, detail: "Photo must be between 1 byte and 10 MB.");

        await using var input = photo.OpenReadStream();
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (output.Length + read > PhotoProcessor.MaxSize)
                return Problem(statusCode: 400, detail: "Photo must be 10 MB or smaller.");
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        try
        {
            var asset = await processor.ProcessAsync(output.ToArray(), cancellationToken);
            db.Photos.Add(asset);
            await db.SaveChangesAsync(cancellationToken);
            return Created(PhotoStore.Url(asset.Id, "display"), new
            {
                asset.Id,
                ThumbnailUrl = PhotoStore.Url(asset.Id, "thumbnail"),
                DisplayUrl = PhotoStore.Url(asset.Id, "display"),
                OriginalUrl = PhotoStore.Url(asset.Id, "original"),
            });
        }
        catch (PhotoValidationException exception)
        {
            logger.LogWarning("Photo upload rejected: {Reason}", exception.Message);
            return Problem(statusCode: 400, detail: exception.Message);
        }
    }

    [HttpGet("{id:guid}/{size}")]
    public async Task<IActionResult> Get(Guid id, string size, CancellationToken cancellationToken)
    {
        if (size is not ("original" or "thumbnail" or "display")) return NotFound();
        var variant = await db.PhotoVariants.AsNoTracking()
            .SingleOrDefaultAsync(photo => photo.PhotoAssetId == id && photo.Size == size, cancellationToken);
        if (variant is null) return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "private, max-age=86400";
        return File(variant.Bytes, variant.ContentType,
            fileDownloadName: size == "original" ? $"photo-{id}{Extension(variant.ContentType)}" : null,
            lastModified: null,
            entityTag: new EntityTagHeaderValue($"\"{id}-{size}\""));
    }

    private static string Extension(string contentType) => contentType switch
    {
        "image/jpeg" => ".jpg", "image/png" => ".png", "image/webp" => ".webp",
        "image/gif" => ".gif", "image/avif" => ".avif", "image/heic" => ".heic", _ => "",
    };
}
