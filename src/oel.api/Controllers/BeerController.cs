using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oel.Api.Contracts;
using Oel.Api.Context;
using Oel.Api.Models;
using Oel.Api.Services;

namespace Oel.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class BeerController(OelContext oelContext, PhotoStore photoStore) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var beers = await oelContext.Beers
            .AsNoTracking()
            .Select(beer => new
            {
                beer.Id,
                beer.Name,
                beer.Brewery,
                beer.CountryCode,
                beer.Style,
                beer.Abv,
                beer.Ibu,
                beer.Appearance,
                beer.TastingNotes,
                beer.GeneralNotes,
                HasPhoto = beer.Photo != null,
                beer.PhotoId,
            })
            .ToListAsync(cancellationToken);

        return Ok(beers.Select(beer => new BeerResponse(
            beer.Id,
            beer.Name,
            beer.Brewery,
            beer.CountryCode,
            beer.Style,
            beer.Abv,
            beer.Ibu,
            beer.Appearance,
            beer.TastingNotes,
            beer.GeneralNotes,
            beer.PhotoId is Guid id ? PhotoStore.Url(id, "display") : beer.HasPhoto ? $"/api/beer/{beer.Id}/photo" : null,
            beer.PhotoId is Guid thumbnailId ? PhotoStore.Url(thumbnailId, "thumbnail") : beer.HasPhoto ? $"/api/beer/{beer.Id}/photo" : null,
            beer.PhotoId is Guid originalId ? PhotoStore.Url(originalId, "original") : beer.HasPhoto ? $"/api/beer/{beer.Id}/photo" : null)));
    }

    [HttpPost]
    public async Task<IActionResult> Post(
        [FromForm] CreateBeerRequest request,
        CancellationToken cancellationToken)
    {
        if (Request.Form.Files.Count > 0)
            return Problem(statusCode: 400, detail: "Upload photos to /api/photo first and submit photoId.");
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            ModelState.AddModelError(nameof(request.Name), "Name is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Brewery))
        {
            ModelState.AddModelError(nameof(request.Brewery), "Brewery is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Style))
        {
            ModelState.AddModelError(nameof(request.Style), "Style is required.");
        }

        if (request.Abv is < 0 or > 100)
        {
            ModelState.AddModelError(nameof(request.Abv), "ABV must be between 0 and 100.");
        }

        if (request.Ibu < 0)
        {
            ModelState.AddModelError(nameof(request.Ibu), "IBU cannot be negative.");
        }

        await using var transaction = await photoStore.BeginChangeAsync(cancellationToken);
        var photoError = await photoStore.ValidateAttachmentAsync(request.PhotoId, null, cancellationToken);
        if (photoError is not null)
        {
            ModelState.AddModelError(nameof(request.PhotoId), photoError);
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var beer = new Beer
        {
            Name = request.Name.Trim(),
            Brewery = request.Brewery.Trim(),
            CountryCode = CountryCatalog.Normalize(request.CountryCode),
            Style = request.Style.Trim(),
            Abv = request.Abv,
            Ibu = request.Ibu,
            Appearance = request.Appearance?.Trim(),
            TastingNotes = request.TastingNotes?.Trim(),
            GeneralNotes = request.GeneralNotes?.Trim(),
            PhotoId = request.PhotoId,
        };

        oelContext.Beers.Add(beer);
        await oelContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Ok(BeerResponse.FromEntity(beer));
    }

    [HttpGet("{id:int}/photo")]
    public async Task<IActionResult> GetPhoto(int id, CancellationToken cancellationToken)
    {
        var photoId = await oelContext.Beers.Where(beer => beer.Id == id)
            .Select(beer => beer.PhotoId).SingleOrDefaultAsync(cancellationToken);
        if (photoId is Guid assetId) return Redirect(PhotoStore.Url(assetId, "original"));

        var photo = await oelContext.Beers
            .AsNoTracking()
            .Where(beer => beer.Id == id)
            .Select(beer => new { beer.Photo, beer.PhotoContentType })
            .SingleOrDefaultAsync(cancellationToken);

        if (photo?.Photo is null || photo.PhotoContentType is null)
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "private, max-age=3600";
        return File(photo.Photo, photo.PhotoContentType);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Put(
        int id,
        [FromForm] UpdateBeerRequest request,
        CancellationToken cancellationToken)
    {
        if (Request.Form.Files.Count > 0)
            return Problem(statusCode: 400, detail: "Upload photos to /api/photo first and submit photoId.");
        await using var transaction = await photoStore.BeginChangeAsync(cancellationToken);
        var beer = await oelContext.Beers
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        if (beer is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            ModelState.AddModelError(nameof(request.Name), "Name is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Brewery))
        {
            ModelState.AddModelError(nameof(request.Brewery), "Brewery is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Style))
        {
            ModelState.AddModelError(nameof(request.Style), "Style is required.");
        }

        if (request.Abv is < 0 or > 100)
        {
            ModelState.AddModelError(nameof(request.Abv), "ABV must be between 0 and 100.");
        }

        if (request.Ibu < 0)
        {
            ModelState.AddModelError(nameof(request.Ibu), "IBU cannot be negative.");
        }

        if (request.RemovePhoto && request.PhotoId is not null)
        {
            ModelState.AddModelError(nameof(request.PhotoId), "A photo cannot be uploaded and removed at the same time.");
        }

        var photoError = await photoStore.ValidateAttachmentAsync(request.PhotoId, beer.PhotoId, cancellationToken);
        if (photoError is not null)
        {
            ModelState.AddModelError(nameof(request.PhotoId), photoError);
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        beer.Name = request.Name.Trim();
        beer.Brewery = request.Brewery.Trim();
        beer.CountryCode = CountryCatalog.Normalize(request.CountryCode);
        beer.Style = request.Style.Trim();
        beer.Abv = request.Abv;
        beer.Ibu = request.Ibu;
        beer.Appearance = NormalizeOptionalText(request.Appearance);
        beer.TastingNotes = NormalizeOptionalText(request.TastingNotes);
        beer.GeneralNotes = NormalizeOptionalText(request.GeneralNotes);

        if (request.PhotoId is not null || request.RemovePhoto)
        {
            beer.PhotoId = request.PhotoId;
            beer.Photo = null;
            beer.PhotoContentType = null;
        }

        await oelContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(BeerResponse.FromEntity(beer));
    }

    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Patch(
        int id,
        [FromBody] BeerPatchRequest request,
        CancellationToken cancellationToken)
    {
        var beer = await oelContext.Beers
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        if (beer is null)
        {
            return NotFound();
        }

        if (request.Name is not null)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                ModelState.AddModelError(nameof(request.Name), "Name cannot be empty.");
            }
            else
            {
                beer.Name = request.Name.Trim();
            }
        }

        if (request.Brewery is not null)
        {
            if (string.IsNullOrWhiteSpace(request.Brewery))
            {
                ModelState.AddModelError(nameof(request.Brewery), "Brewery cannot be empty.");
            }
            else
            {
                beer.Brewery = request.Brewery.Trim();
            }
        }

        if (request.Style is not null)
        {
            if (string.IsNullOrWhiteSpace(request.Style))
            {
                ModelState.AddModelError(nameof(request.Style), "Style cannot be empty.");
            }
            else
            {
                beer.Style = request.Style.Trim();
            }
        }

        if (request.CountryCode is not null)
        {
            beer.CountryCode = CountryCatalog.Normalize(request.CountryCode);
        }

        if (request.Abv is not null)
        {
            if (request.Abv is < 0 or > 100)
            {
                ModelState.AddModelError(nameof(request.Abv), "ABV must be between 0 and 100.");
            }
            else
            {
                beer.Abv = request.Abv;
            }
        }

        if (request.Ibu is not null)
        {
            if (request.Ibu < 0)
            {
                ModelState.AddModelError(nameof(request.Ibu), "IBU cannot be negative.");
            }
            else
            {
                beer.Ibu = request.Ibu;
            }
        }

        if (request.Appearance is not null)
        {
            beer.Appearance = request.Appearance.Trim();
        }

        if (request.TastingNotes is not null)
        {
            beer.TastingNotes = request.TastingNotes.Trim();
        }

        if (request.GeneralNotes is not null)
        {
            beer.GeneralNotes = request.GeneralNotes.Trim();
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        await oelContext.SaveChangesAsync(cancellationToken);
        return Ok(BeerResponse.FromEntity(beer));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var beer = await oelContext.Beers
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        if (beer is null)
        {
            return NotFound();
        }

        oelContext.Beers.Remove(beer);
        await oelContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private static string? NormalizeOptionalText(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrEmpty(normalized) ? null : normalized;
    }
}
