using System.Windows;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
 private void WorldPathPan_Click(object sender,RoutedEventArgs e) {drawingPath=false;SetPanMode(true);WorldStatusText.Text="Pan: left drag; middle drag or Shift+right drag also pans at any time.";}
 private void WorldLiftPath_Click(object sender,RoutedEventArgs e)
 {
  if(SelectedPath is not {} path)return;
  int count=Services.WorldSurfacePathDrawing.LiftAboveLots(path,Models);
  WorldStatusText.Text=$"Raised {count} path points above lot paving; XY positions retained. Save the view to keep the change.";
 }
 public bool SelectPath(Guid pathId)
 {
  var path=Paths.Items.FirstOrDefault(p=>p.PathId==pathId);if(path is null)return false;
  WorldPathSelector.SelectedItem=path;return true;
 }
 private void WorldRouteDesigner_Click(object sender,RoutedEventArgs e)
 {
  try
  {
   CommitPathEdits();Playback.Stop();
   var dialog=new WorldPathRouteDesignerWindow(this,SelectedPath) {Owner=Window.GetWindow(this)};
   dialog.ShowDialog();
  }
  catch(Exception error) when(error is ArgumentException or InvalidOperationException) {WorldStatusText.Text=error.Message;}
 }
}
