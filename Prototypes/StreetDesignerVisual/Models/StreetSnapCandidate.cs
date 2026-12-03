namespace StreetDesignerVisual.Models;
public sealed record StreetSnapCandidate(StreetEndpoint Moving, StreetEndpoint Target, double Distance);
