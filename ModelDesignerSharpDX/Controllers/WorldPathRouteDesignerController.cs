using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed record WorldRouteCandidate(WorldPathDefinition Path,string Label);
public sealed class WorldPathRouteDesignerController
{
 private readonly WorldPathRouteDesignerWindow view;
 private readonly ModelWorldSharpDXUC world;
 private readonly Dictionary<Guid,WorldPathRouteSet> sets=new();
 public List<WorldPathDefinition> Drafts {get;}
 public WorldRouteControlAssignmentController Controls {get;}
 public WorldPathDefinition? Root=>view.StartPathSelector.SelectedItem as WorldPathDefinition;
 public WorldPathDefinition? SelectedPath {get;private set;}
 private WorldPathRoute? Alternative=>view.RouteAlternatives.SelectedItem as WorldPathRoute;
 private WorldPathRoute? editingAlternative;
 private bool updating;
 private Point? pan;
 private double panX,panY;
 public WorldPathRouteDesignerController(WorldPathRouteDesignerWindow view,ModelWorldSharpDXUC world,WorldPathDefinition? start)
 {
  this.view=view;this.world=world;
  Drafts=WorldPathSerialization.Read(WorldPathSerialization.Write(world.Paths.Items));
  foreach(var p in Drafts) sets[p.PathId]=p.RouteSet??new();
  Controls = new WorldRouteControlAssignmentController(view, world, this);
  view.RouteSelectionMode.ItemsSource=new[]{"Alternate","Random","First route"};
  view.StartPathSelector.ItemsSource=Drafts;
  view.StartPathSelector.SelectedItem=Drafts.FirstOrDefault(p=>p.PathId==start?.PathId)??Drafts.FirstOrDefault();
  StartChanged();
 }
 public void StartChanged()
 {
  if(updating||Root is not {} root)return;
  Rename();updating=true;
  view.UseRouteSet.IsChecked=root.RouteSet is not null;
  view.RouteSelectionMode.SelectedItem=sets[root.PathId].Mode;
  view.RouteAlternatives.ItemsSource=sets[root.PathId].Routes;
  view.RouteAlternatives.SelectedIndex=sets[root.PathId].Routes.Count>0?0:-1;
  updating=false;AlternativeChanged();Pick(root.PathId);
 }
 public void Pick(Guid id)
 {
  SelectedPath=Drafts.Single(p=>p.PathId==id);
  Controls.Refresh();
  world.SelectPath(id);
  view.ActivePathLabel.Text=SelectedPath.Name;
  view.NextConnectionLabel.Text=SelectedPath.PathId==Root?.PathId && Root.RouteSet is not null?"Route set selects the continuation ("+Root.RouteSet.Mode+").":SelectedPath.NextPathId is Guid next?"Next: "+(Drafts.FirstOrDefault(p=>p.PathId==next)?.Name??"missing path"):"Stops at this path's end.";
  var candidates=Drafts.Where(p=>WorldRouteProgram.CanConnect(SelectedPath,p))
   .OrderBy(p=>Math.Abs(WorldRouteProgram.TurnAngle(SelectedPath,p)))
   .Select(p=> {double angle=WorldRouteProgram.TurnAngle(SelectedPath,p);string turn=Math.Abs(angle)<25?"Straight":angle>0?"Left":"Right";return new WorldRouteCandidate(p,turn+" — "+p.Name);}).ToArray();
  view.ConnectedPathSelector.ItemsSource=candidates;view.ConnectedPathSelector.SelectedIndex=candidates.Length>0?0:-1;
  Draw();
 }
 public void Connect()=>Run(()=> {if(SelectedPath is null||view.ConnectedPathSelector.SelectedItem is not WorldRouteCandidate next)throw new ArgumentException("Select a path and a matching next path.");SelectedPath.NextPathId=next.Path.PathId;Pick(next.Path.PathId);Status("Connection added. Continue selecting matching next paths, then Apply.");});
 public void Disconnect(){if(SelectedPath is null)return;SelectedPath.NextPathId=null;Pick(SelectedPath.PathId);}
 public void SetEnabled(){if(updating||Root is null)return;Root.RouteSet=view.UseRouteSet.IsChecked==true?sets[Root.PathId]:null;}
 public void ModeChanged(){if(updating||Root is null)return;sets[Root.PathId].Mode=view.RouteSelectionMode.SelectedItem as string??"Alternate";}
 public void NewAlternative()
 {
  if(Root is null)return;Rename();var set=sets[Root.PathId];
  var route=new WorldPathRoute{Name="Route "+(set.Routes.Count+1),PathIds=new(){Root.PathId}};set.Routes.Add(route);
  Root.RouteSet=set;view.UseRouteSet.IsChecked=true;view.RouteAlternatives.Items.Refresh();view.RouteAlternatives.SelectedItem=route;
  Pick(Root.PathId);Status("Name this alternative, then append matching segments. Create another alternative for a different turn.");
 }
 public void AlternativeChanged()
 {
  if(updating)return;
  Rename();editingAlternative=Alternative;
  view.AlternativeName.Text=Alternative?.Name??"";
  RefreshSegments();
  if(Alternative?.PathIds.LastOrDefault() is Guid id && id!=Guid.Empty && Drafts.Any(p=>p.PathId==id))Pick(id);
 }
 public void Rename(){if(editingAlternative is {} route && !string.IsNullOrWhiteSpace(view.AlternativeName.Text)){route.Name=view.AlternativeName.Text.Trim();view.RouteAlternatives.Items.Refresh();}}
 public void DeleteAlternative()
 {
  if(Root is null||Alternative is null)return;
  sets[Root.PathId].Routes.Remove(Alternative);view.RouteAlternatives.Items.Refresh();view.RouteAlternatives.SelectedIndex=sets[Root.PathId].Routes.Count>0?0:-1;AlternativeChanged();
 }
 public void MoveAlternative(int direction)
 {
  if(Root is null||Alternative is not {} selected)return;
  var routes=sets[Root.PathId].Routes;int i=routes.IndexOf(selected),j=i+direction;if(j<0||j>=routes.Count)return;
  routes.RemoveAt(i);routes.Insert(j,selected);view.RouteAlternatives.Items.Refresh();view.RouteAlternatives.SelectedItem=selected;
 }
 public void AppendNext()=>Run(()=> {if(view.ConnectedPathSelector.SelectedItem is not WorldRouteCandidate next)throw new ArgumentException("Choose a matching next path.");Append(next.Path);});
 public void AppendSelected()=>Run(()=> {if(SelectedPath is {} path)Append(path);});
 private void Append(WorldPathDefinition path)
 {
  if(Alternative is not {} route)throw new ArgumentException("Create or select a route alternative first.");
  var last=Drafts.Single(p=>p.PathId==route.PathIds[^1]);
  if(route.PathIds.Contains(path.PathId)||!WorldRouteProgram.CanConnect(last,path))throw new ArgumentException("Append a path whose start meets this alternative's last endpoint, in the direction of travel.");
  route.PathIds.Add(path.PathId);RefreshSegments();Pick(path.PathId);
 }
 public void RemoveLast(){if(Alternative is not {} route||route.PathIds.Count<=1)return;route.PathIds.RemoveAt(route.PathIds.Count-1);RefreshSegments();Pick(route.PathIds[^1]);}
 private void RefreshSegments(){view.AlternativeSegments.ItemsSource=Alternative?.PathIds.Select((id,i)=>(i+1)+". "+(Drafts.FirstOrDefault(p=>p.PathId==id)?.Name??"missing path")).ToArray();Draw();}
 public void Reset(){if(Root is not null)Root.RouteSetNextIndex=0;Status("The next Play will use the first alternative.");}
 public void Apply()=>Run(()=>
 {
  Rename();ModeChanged();SetEnabled();WorldRouteProgram.Validate(Drafts);
  foreach(var path in world.Paths.Items)
  {
   var draft=Drafts.Single(p=>p.PathId==path.PathId);
   path.NextPathId=draft.NextPathId;
   path.RouteSet=draft.RouteSet;
   path.RouteSetNextIndex=draft.RouteSetNextIndex;
   path.TargetInstanceId = draft.TargetInstanceId;
  }
  if(Root is not null)world.SelectPath(Root.PathId);
  world.WorldStatusText.Text="Path assignments, connections and route sets applied. Save the Studio view to retain them.";
  view.DialogResult=true;
 });
 private void Run(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException){Status(e.Message);}}
 private void Status(string text)=>view.RouteDesignerStatus.Text=text;
 public void Fit(){view.RouteCanvas.Width=Math.Max(400,view.RouteScroll.ViewportWidth>0?view.RouteScroll.ViewportWidth:800);view.RouteCanvas.Height=Math.Max(350,view.RouteScroll.ViewportHeight>0?view.RouteScroll.ViewportHeight:650);Draw();}
 public void Zoom(double amount){view.RouteCanvas.Width=Math.Clamp(view.RouteCanvas.Width*amount,300,10000);view.RouteCanvas.Height=Math.Clamp(view.RouteCanvas.Height*amount,250,10000);Draw();}
 public void PanDown(MouseButtonEventArgs e){if(e.ChangedButton!=MouseButton.Middle)return;pan=e.GetPosition(view.RouteScroll);panX=view.RouteScroll.HorizontalOffset;panY=view.RouteScroll.VerticalOffset;view.RouteScroll.CaptureMouse();e.Handled=true;}
 public void PanMove(MouseEventArgs e){if(pan is not Point p)return;var q=e.GetPosition(view.RouteScroll);view.RouteScroll.ScrollToHorizontalOffset(panX+p.X-q.X);view.RouteScroll.ScrollToVerticalOffset(panY+p.Y-q.Y);}
 public void PanUp(MouseButtonEventArgs e){if(e.ChangedButton!=MouseButton.Middle)return;pan=null;view.RouteScroll.ReleaseMouseCapture();e.Handled=true;}
 public IReadOnlyList<WorldModelInstance> AssignedControls()
 {
  var ids=Drafts.SelectMany(p=>new[]{p.TargetInstanceId,p.ActionTargetInstanceId}).Concat(Drafts.SelectMany(p=>p.Keyframes.Select(k=>k.TargetInstanceId))).Where(id=>id!=Guid.Empty).ToHashSet();
  var streets=world.Models.Items.Where(m=>StreetDocument.IsStreet(m.ModelPath)).Select(m=>m.InstanceId).ToHashSet();
  return world.Models.Items.Where(m=>m.IsVisible && (ids.Contains(m.InstanceId)||streets.Contains(m.ParentInstanceId))).ToArray();
 }
 public void Draw()
 {
  view.RouteCanvas.Children.Clear();
  var controls=view.ShowAssignedControls.IsChecked==true?Controls.SceneControls.Where(model=>model.IsVisible).ToArray():Array.Empty<WorldModelInstance>();
  var points=Drafts.SelectMany(p=>p.Points).Concat(controls.Select(m=> {var c=world.Models.GetControl(m.InstanceId);var p=c.Transform.Transform(c.Pivot);return new WorldPathPoint{X=p.X,Y=p.Y,Z=p.Z};})).ToArray();if(points.Length==0)return;
  double x=points.Min(p=>p.X),y=points.Min(p=>p.Y),w=Math.Max(1,points.Max(p=>p.X)-x),h=Math.Max(1,points.Max(p=>p.Y)-y);
  double scale=Math.Min((view.RouteCanvas.Width-60)/w,(view.RouteCanvas.Height-60)/h);
  Point P(WorldPathPoint p)=>new(30+(p.X-x)*scale,view.RouteCanvas.Height-30-(p.Y-y)*scale);
  var routeIds=Alternative?.PathIds.ToHashSet()??new();
  foreach(var path in Drafts.Where(p=>p.Points.Count>=2))
  {
   bool selected=path.PathId==SelectedPath?.PathId;
   var brush=selected?Brushes.White:routeIds.Contains(path.PathId)?Brushes.Cyan:(Brush)new BrushConverter().ConvertFromString(path.Color)!;
   var line=new Polyline {Stroke=brush,StrokeThickness=selected?5:routeIds.Contains(path.PathId)?3.5:2,Opacity=selected||routeIds.Contains(path.PathId)?1:.65,ToolTip=path.Name,Cursor=Cursors.Hand};
   foreach(var point in path.Points)line.Points.Add(P(point));
   line.MouseLeftButtonDown+=(_,e)=>{Pick(path.PathId);e.Handled=true;};view.RouteCanvas.Children.Add(line);
   var end=P(path.Points[^1]);var previous=P(path.Points[^2]);var d=end-previous;
   if(d.Length>.01){d.Normalize();var side=new Vector(-d.Y,d.X);var arrow=new Polygon{Fill=brush,IsHitTestVisible=false};arrow.Points.Add(end);arrow.Points.Add(end-d*10+side*4);arrow.Points.Add(end-d*10-side*4);view.RouteCanvas.Children.Add(arrow);}
   if(selected)
   {
    Dot(P(path.Points[0]),Brushes.LimeGreen);Dot(end,Brushes.OrangeRed);
   }
   if(view.ShowRouteLabels.IsChecked==true)
   {var label=new TextBlock{Text=path.Name,Foreground=brush,FontSize=10,IsHitTestVisible=false};var p=P(path.Points[path.Points.Count/2]);Canvas.SetLeft(label,p.X+4);Canvas.SetTop(label,p.Y+4);view.RouteCanvas.Children.Add(label);}
  }
  foreach(var model in controls)
  {
   var control=world.Models.GetControl(model.InstanceId);var position=control.Transform.Transform(control.Pivot);var at=P(new WorldPathPoint{X=position.X,Y=position.Y,Z=position.Z});
   var icon=new Border {Width=14,Height=14,Background=model.InstanceId==Controls.SelectedControl?.InstanceId?Brushes.LimeGreen:Brushes.Gold,BorderBrush=Brushes.White,BorderThickness=new Thickness(1),ToolTip=model.Name+" — click to select for path assignment",Cursor=Cursors.Hand};
   icon.MouseLeftButtonDown+=(_,e)=>{Controls.Select(model.InstanceId);e.Handled=true;};
   Canvas.SetLeft(icon,at.X-7);Canvas.SetTop(icon,at.Y-7);view.RouteCanvas.Children.Add(icon);
   var label=new TextBlock {Text=model.Name,Foreground=Brushes.Gold,Background=new SolidColorBrush(Color.FromArgb(210,16,21,28)),FontSize=12,IsHitTestVisible=false};Canvas.SetLeft(label,at.X+10);Canvas.SetTop(label,at.Y-8);view.RouteCanvas.Children.Add(label);
  }
 }
 private void Dot(Point point,Brush brush){var dot=new Ellipse{Width=10,Height=10,Fill=brush,IsHitTestVisible=false};Canvas.SetLeft(dot,point.X-5);Canvas.SetTop(dot,point.Y-5);view.RouteCanvas.Children.Add(dot);}
}
