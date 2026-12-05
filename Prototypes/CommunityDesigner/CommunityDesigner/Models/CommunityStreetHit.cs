using System.Windows.Media.Media3D;
namespace CommunityDesigner.Models;
public sealed record CommunityStreetHit(Guid InstanceId, Point3D Start, Point3D End, Point3D Position, Vector3D Direction, double Distance, double Length);
