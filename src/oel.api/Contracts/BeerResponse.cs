using Oel.Api.Models;
using Oel.Api.Services;

namespace Oel.Api.Contracts;

public sealed record BeerResponse(
    int Id,
    string Name,
    string Brewery,
    string? CountryCode,
    string Style,
    double? Abv,
    int? Ibu,
    string? Appearance,
    string? TastingNotes,
    string? GeneralNotes,
    string? PhotoUrl,
    string? ThumbnailUrl,
    string? OriginalPhotoUrl)
{
    public static BeerResponse FromEntity(Beer beer) => new(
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
        beer.PhotoId is Guid id ? PhotoStore.Url(id, "display")
            : beer.Photo is null ? null : $"/api/beer/{beer.Id}/photo",
        beer.PhotoId is Guid thumbnailId ? PhotoStore.Url(thumbnailId, "thumbnail")
            : beer.Photo is null ? null : $"/api/beer/{beer.Id}/photo",
        beer.PhotoId is Guid originalId ? PhotoStore.Url(originalId, "original")
            : beer.Photo is null ? null : $"/api/beer/{beer.Id}/photo");
}
