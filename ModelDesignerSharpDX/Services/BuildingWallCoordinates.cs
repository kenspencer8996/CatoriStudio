using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class BuildingWallCoordinates
{
 public static double Span(BuildingDefinition b,BuildingWallSide wall)=>wall is BuildingWallSide.Left or BuildingWallSide.Right?b.Depth-2*b.WallThickness:b.Width;
 public static double AlongSign(BuildingWallSide wall)=>wall is BuildingWallSide.Rear or BuildingWallSide.Left?-1:1;
 public static Point3D Center(BuildingDefinition b,BuildingWallSide wall)=>wall switch {BuildingWallSide.Front=>new(0,-b.Depth/2,0),BuildingWallSide.Rear=>new(0,b.Depth/2,0),BuildingWallSide.Left=>new(-b.Width/2,0,0),_=>new(b.Width/2,0,0)};
 public static Vector3D Outward(BuildingWallSide wall)=>wall switch {BuildingWallSide.Front=>new(0,-1,0),BuildingWallSide.Rear=>new(0,1,0),BuildingWallSide.Left=>new(-1,0,0),_=>new(1,0,0)};
 public static Vector3D Tangent(BuildingWallSide wall)=>wall switch {BuildingWallSide.Front=>new(1,0,0),BuildingWallSide.Rear=>new(-1,0,0),BuildingWallSide.Left=>new(0,-1,0),_=>new(0,1,0)};
 public static Point3D DoorCenter(BuildingDefinition b,BuildingDoorDefinition door)=>Center(b,door.Wall)+Tangent(door.Wall)*door.Position;
 public static Transform3D FromFront(BuildingDefinition b,BuildingWallSide wall)
 {
  double angle=wall switch {BuildingWallSide.Rear=>180,BuildingWallSide.Left=>-90,BuildingWallSide.Right=>90,_=>0};
  var matrix=Matrix3D.Identity;matrix.Rotate(new Quaternion(new Vector3D(0,0,1),angle));var center=matrix.Transform(new Point3D(0,-b.Depth/2,0));matrix.Translate(Center(b,wall)-center);return new MatrixTransform3D(matrix);
 }
}
