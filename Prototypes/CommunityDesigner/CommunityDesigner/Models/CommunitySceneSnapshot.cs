namespace CommunityDesigner.Models;
public sealed record CommunitySceneSnapshot(string Document, IReadOnlyDictionary<Guid, CommunityModelGeometry> Geometry);
