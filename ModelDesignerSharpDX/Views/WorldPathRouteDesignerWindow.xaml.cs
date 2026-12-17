using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Views;
public partial class WorldPathRouteDesignerWindow : Window
{
 public WorldPathRouteDesignerController Controller { get; }
 public WorldPathRouteDesignerWindow(ModelWorldSharpDXUC world, WorldPathDefinition? start)
 {
  InitializeComponent(); Controller = new(this,world,start); Loaded += (_,_)=>Controller.Fit();
 }
 private void Start_Changed(object s,SelectionChangedEventArgs e)=>Controller?.StartChanged();
 private void Alternative_Changed(object s,SelectionChangedEventArgs e)=>Controller?.AlternativeChanged();
 private void SetEnabled_Changed(object s,RoutedEventArgs e)=>Controller?.SetEnabled();
 private void Mode_Changed(object s,SelectionChangedEventArgs e)=>Controller?.ModeChanged();
 private void Name_Changed(object s,RoutedEventArgs e)=>Controller?.Rename();
 private void Connect_Click(object s,RoutedEventArgs e)=>Controller.Connect();
 private void Disconnect_Click(object s,RoutedEventArgs e)=>Controller.Disconnect();
 private void NewAlternative_Click(object s,RoutedEventArgs e)=>Controller.NewAlternative();
 private void DeleteAlternative_Click(object s,RoutedEventArgs e)=>Controller.DeleteAlternative();
 private void AlternativeUp_Click(object s,RoutedEventArgs e)=>Controller.MoveAlternative(-1);
 private void AlternativeDown_Click(object s,RoutedEventArgs e)=>Controller.MoveAlternative(1);
 private void AppendNext_Click(object s,RoutedEventArgs e)=>Controller.AppendNext();
 private void AppendSelected_Click(object s,RoutedEventArgs e)=>Controller.AppendSelected();
 private void RemoveLast_Click(object s,RoutedEventArgs e)=>Controller.RemoveLast();
 private void Reset_Click(object s,RoutedEventArgs e)=>Controller.Reset();
 private void Apply_Click(object s,RoutedEventArgs e)=>Controller.Apply();
 private void Fit_Click(object s,RoutedEventArgs e)=>Controller.Fit();
 private void ZoomIn_Click(object s,RoutedEventArgs e)=>Controller.Zoom(1.25);
 private void ZoomOut_Click(object s,RoutedEventArgs e)=>Controller.Zoom(.8);
 private void Labels_Changed(object s,RoutedEventArgs e)=>Controller?.Draw();
 private void Map_Wheel(object s,MouseWheelEventArgs e) {Controller?.Zoom(e.Delta>0?1.2:1/1.2);e.Handled=true;}
 private void Map_Down(object s,MouseButtonEventArgs e)=>Controller?.PanDown(e);
 private void Map_Move(object s,MouseEventArgs e)=>Controller?.PanMove(e);
 private void Map_Up(object s,MouseButtonEventArgs e)=>Controller?.PanUp(e);
 private void SceneControl_Changed(object sender, SelectionChangedEventArgs e)
 {
  Controller?.Controls.SelectionChanged();
 }
 private void AssignSceneControl_Click(object sender, RoutedEventArgs e)
 {
  Controller.Controls.Assign();
 }
 private void ClearSceneControl_Click(object sender, RoutedEventArgs e)
 {
  Controller.Controls.Clear();
 }
}
