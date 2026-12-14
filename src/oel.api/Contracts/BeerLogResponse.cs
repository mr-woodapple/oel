using Oel.Api.Models;
using Oel.Api.Services;

namespace Oel.Api.Contracts;

public sealed record BeerLogResponse(
    int Id,
    double Rating,
    Enums.ServingFormats Format,
    BeerLogLocationResponse? Location,
    DateTimeOffset DateLogged,
    int BeerId,
    string? PhotoUrl,
    string? ThumbnailUrl,
    string? OriginalPhotoUrl)
{
    public static BeerLogResponse FromEntity(BeerLog beerLog) => new(
        beerLog.Id,
        beerLog.Rating,
        beerLog.Format,
        BeerLogLocationResponse.FromEntity(beerLog),
        beerLog.DateLogged,
        beerLog.BeerId,
        beerLog.PhotoId is Guid id ? PhotoStore.Url(id, "display")
            : beerLog.Photo is null ? null : $"/api/beerlog/{beerLog.Id}/photo",
        beerLog.PhotoId is Guid thumbnailId ? PhotoStore.Url(thumbnailId, "thumbnail")
            : beerLog.Photo is null ? null : $"/api/beerlog/{beerLog.Id}/photo",
        beerLog.PhotoId is Guid originalId ? PhotoStore.Url(originalId, "original")
            : beerLog.Photo is null ? null : $"/api/beerlog/{beerLog.Id}/photo");
}

public sealed record BeerLogLocationResponse(
    string? Name,
    double? Latitude,
    double? Longitude)
{
    public static BeerLogLocationResponse? FromEntity(BeerLog beerLog) =>
        beerLog.LocationName is null && beerLog.Latitude is null && beerLog.Longitude is null
            ? null
            : new BeerLogLocationResponse(
                beerLog.LocationName,
                beerLog.Latitude,
                beerLog.Longitude);
}
