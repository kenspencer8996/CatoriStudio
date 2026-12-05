using System.Windows.Media.Media3D;
namespace CommunityDesigner.Models;
public sealed record CommunityModelGeometry(Matrix3D Transform, Rect3D Bounds);
