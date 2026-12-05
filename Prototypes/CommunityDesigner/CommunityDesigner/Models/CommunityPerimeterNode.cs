using System.Windows.Media.Media3D;
namespace CommunityDesigner.Models;
public sealed record CommunityPerimeterNode(Point3D Position, int[] Arms, CommunityEndpoint? Entrance = null);
