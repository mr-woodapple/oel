using Oel.Api.Enums;

namespace Oel.Api.Contracts;

public sealed class UpdateBeerLogRequest
{
    public double Rating { get; init; }
    public ServingFormats Format { get; init; }
    public BeerLogLocationRequest? Location { get; init; }
    public DateTimeOffset? DateLogged { get; init; }
    public int BeerId { get; init; }
    public Guid? PhotoId { get; init; }
    public bool RemovePhoto { get; init; }
}
