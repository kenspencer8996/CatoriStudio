using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ProjectionCamera = HelixToolkit.Wpf.SharpDX.ProjectionCamera;
using PerspectiveCamera = HelixToolkit.Wpf.SharpDX.PerspectiveCamera;
using OrthographicCamera = HelixToolkit.Wpf.SharpDX.OrthographicCamera;
namespace ModelDesignerSharpDX.Services;
public sealed class ScreenSpacePan
{
 private Point? start;
 private Point3D position;
 private Vector3D look,right,up;
 private double scale;
 public bool Begin(Viewport3DX viewport,Point pointer)
 {
  if(viewport.Camera is not ProjectionCamera camera || camera.LookDirection.LengthSquared<.000001)return false;
  start=pointer;position=camera.Position;look=camera.LookDirection;
  var forward=look;forward.Normalize();right=Vector3D.CrossProduct(forward,camera.UpDirection);
  if(right.LengthSquared<.000001){start=null;return false;}right.Normalize();up=Vector3D.CrossProduct(right,forward);up.Normalize();
  double width=camera is OrthographicCamera ortho?ortho.Width:2*look.Length*Math.Tan((camera as PerspectiveCamera)?.FieldOfView*Math.PI/360??Math.PI/8);
  scale=width/Math.Max(1,viewport.ActualWidth);return true;
 }
 public void Move(Viewport3DX viewport,Point pointer)
 {
  if(start is not Point p || viewport.Camera is not ProjectionCamera camera)return;
  camera.Position=position+(right*(p.X-pointer.X)+up*(pointer.Y-p.Y))*scale;
  camera.LookDirection=look;
 }
 public void End()=>start=null;
}
public sealed class ViewportPanGesture : IDisposable
{
 private readonly Viewport3DX viewport;
 private readonly ScreenSpacePan state=new();
 private bool dragging;
 public ViewportPanGesture(Viewport3DX viewport){this.viewport=viewport;viewport.PreviewMouseDown+=Down;viewport.PreviewMouseMove+=Move;viewport.PreviewMouseUp+=Up;viewport.LostMouseCapture+=Lost;}
 private void Down(object s,MouseButtonEventArgs e)
 {
  if(e.ChangedButton!=MouseButton.Middle && !(e.ChangedButton==MouseButton.Right && (Keyboard.Modifiers&ModifierKeys.Shift)!=0))return;
  if(!state.Begin(viewport,e.GetPosition(viewport)))return;
  dragging=true;viewport.CaptureMouse();e.Handled=true;
 }
 private void Move(object s,MouseEventArgs e){if(!dragging)return;state.Move(viewport,e.GetPosition(viewport));e.Handled=true;}
 private void Up(object s,MouseButtonEventArgs e){if(!dragging)return;dragging=false;state.End();viewport.ReleaseMouseCapture();e.Handled=true;}
 private void Lost(object s,MouseEventArgs e){dragging=false;state.End();}
 public void Dispose(){viewport.PreviewMouseDown-=Down;viewport.PreviewMouseMove-=Move;viewport.PreviewMouseUp-=Up;viewport.LostMouseCapture-=Lost;}
}
