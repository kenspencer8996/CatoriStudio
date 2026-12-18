using System.IO;
using HelixToolkit.Wpf.SharpDX;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Microsoft.Win32;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class WorldBuildingController
{
    private readonly ModelWorldSharpDXUC view;
    public WorldBuildingController(ModelWorldSharpDXUC view)
    {
        this.view = view;
    }
    public void DropComponent(System.Windows.Point pointer, bool preserveHeight = false)
    {
        if (preserveHeight || view.Models.Selected is not { } child)
        {
            return;
        }
        var target = view.ActiveViewport.FindHits(pointer).OrderBy(hit => hit.Distance)
            .Select(hit => view.Models.FindHit(hit.ModelHit)).FirstOrDefault(model => model is not null && model.InstanceId != child.InstanceId);
        CompleteDrop(target, preserveHeight);
    }
    public void CompleteDrop(WorldModelInstance? target, bool preserveHeight)
    {
        if (preserveHeight || view.Models.Selected is not { } child || target is null
            || target.InstanceId == child.InstanceId || child.ParentInstanceId == target.InstanceId
            || !BuildingDocument.IsBuilding(target.ModelPath))
        {
            return;
        }
        Run(() =>
        {
            view.Models.AttachToBuilding(child.InstanceId, target.InstanceId);
            WorldWidgetPlacementController.SnapToFloor(view.Models, child.InstanceId, target.InstanceId);
            view.WorldStatusText.Text = child.Name + " is now a child of " + target.Name + ". Right-click to detach.";
        });
    }
    public void AddSaved()
    {
        var picker = new OpenFileDialog { Filter = "Building definitions (*.building.json;*.json)|*.building.json;*.json", CheckFileExists = true };
        if (picker.ShowDialog(Window.GetWindow(view)) == true)
        {
            Run(() => Add(BuildingDocument.Read(picker.FileName)));
        }
    }
    public void Create()
    {
        Edit(null, false);
    }
    public void EditExisting()
    {
        Edit(view.Models.Selected, false);
    }
    public void CopyAndEdit()
    {
        Edit(view.Models.Selected, true);
    }
    public void Edit(WorldModelInstance? original, bool copy)
    {
        Run(() =>
        {
            if (original is not null && !BuildingDocument.IsBuilding(original.ModelPath))
            {
                return;
            }
            var definition = original is null ? new BuildingDefinition() : BuildingDocument.Clone(BuildingDocument.Read(original.ModelPath), copy);
            Guid previousId = definition.Id;
            var dialog = new BuildingBuilderWindow { Owner = Window.GetWindow(view) };
            dialog.Controller.Load(definition, definition.SourcePath);
            WorldModelInstance? applied = copy ? null : original;
            void ApplySaved(BuildingDefinition result)
            {
                if (applied is null || result.Id != previousId)
                {
                    applied = Add(result, original);
                    previousId = result.Id;
                }
                else
                {
                    RefreshDefinition(result);
                }
                view.WorldStatusText.Text = "Saved building applied to this scene. Save the view to retain the scene.";
            }
            dialog.Controller.Saved += ApplySaved;
            try
            {
                dialog.ShowDialog();
            }
            finally
            {
                dialog.Controller.Saved -= ApplySaved;
            }
        });
    }
    public void CopyOnly()
    {
        Run(() =>
        {
            if (view.Models.Selected is { } original && BuildingDocument.IsBuilding(original.ModelPath))
            {
                Add(BuildingDocument.Clone(BuildingDocument.Read(original.ModelPath), true), original);
            }
        });
    }
    public WorldModelInstance Add(BuildingDefinition definition, WorldModelInstance? original = null)
    {
        var instance = new WorldModelInstance
        {
            Name = definition.Name,
            ModelPath = BuildingDocument.Encode(definition),
            SourceYUp = false,
            X = original is null ? 0 : original.X + view.Models.GetControl(original.InstanceId).WorldBounds.SizeX + 4,
            Y = original?.Y ?? 0,
            Z = original?.Z ?? 0,
            RotationX = original?.RotationX ?? 0,
            RotationY = original?.RotationY ?? 0,
            RotationZ = original?.RotationZ ?? 0,
            ScaleX = original?.ScaleX ?? 1,
            ScaleY = original?.ScaleY ?? 1,
            ScaleZ = original?.ScaleZ ?? 1
        };
        view.Models.Add(instance);
        RegenerateSite(instance);
        return instance;
    }
    public void RefreshDefinition(BuildingDefinition definition)
    {
        string encoded = BuildingDocument.Encode(definition);
        var matches = view.Models.Items.Where(item => BuildingDocument.IsBuilding(item.ModelPath) && BuildingDocument.Read(item.ModelPath).Id == definition.Id).ToArray();
        view.Playback.Stop();
        foreach (var item in matches)
        {
            var previous=BuildingDocument.Read(item.ModelPath).Site;
            var updated=BuildingDocument.Read(encoded);
            // A shared asset can be placed on several lots of different sizes.
            updated.Site.BoundLotWidth=previous.BoundLotWidth;
            updated.Site.BoundLotDepth=previous.BoundLotDepth;
            if (updated.Site.AutoSize && previous.BoundLotWidth>0 && previous.BoundLotDepth>0)
            {
                updated.Site.LotWidth=previous.BoundLotWidth/Math.Abs(item.ScaleX);
                updated.Site.LotDepth=previous.BoundLotDepth/Math.Abs(item.ScaleY);
            }
            view.Models.ReplaceAsset(item.InstanceId, BuildingDocument.Encode(updated));
            RegenerateSite(item);
        }
    }
    public void RefreshSaved()
    {
        Run(() =>
        {
            if (view.Models.Selected is { } selected && BuildingDocument.IsBuilding(selected.ModelPath))
            {
                string path = BuildingDocument.Read(selected.ModelPath).SourcePath;
                if (string.IsNullOrWhiteSpace(path))
                {
                    throw new InvalidOperationException("This building has no saved definition file. Use Edit existing building to save it first.");
                }
                RefreshDefinition(BuildingDocument.Read(path));
            }
        });
    }
    public void FitSiteToStreet()
    {
        Run(() =>
        {
            if (view.Models.Selected is not { } selected || !BuildingDocument.IsBuilding(selected.ModelPath)) return;
            var lots = view.Models.Items.Where(m => StreetDocument.IsStreet(m.ModelPath))
                .SelectMany(m => StreetLayout.Information(StreetDocument.Read(m.ModelPath), view.Models.GetControl(m.InstanceId).Transform).Frontage)
                .OrderBy(l => Math.Pow(l.X-selected.X,2)+Math.Pow(l.Y-selected.Y,2)).ToArray();
            if (lots.Length == 0) throw new InvalidOperationException("Add a street with building frontage enabled first.");
            var lot=lots[0];
            var b=BuildingDocument.Read(selected.ModelPath);
            b.Site.Enabled=true;
            b.Site.BoundLotWidth=lot.AvailableFrontage; b.Site.BoundLotDepth=lot.LotDepth;
            b.Site.LotWidth=lot.AvailableFrontage / selected.ScaleX;
            b.Site.LotDepth=lot.LotDepth / selected.ScaleY;
            selected.RotationX=0; selected.RotationY=0;
            selected.RotationZ=lot.FacingDegrees+90;
            selected.X=lot.X; selected.Y=lot.Y; selected.Z=lot.Z;
            view.Models.ReplaceAsset(selected.InstanceId,BuildingDocument.Encode(b));
            RegenerateSite(selected);
            view.WorldStatusText.Text="Site fitted to street lot. " + BuildingSiteLayout.Create(b).ParkingSpaces + " parking spaces fit. Save the view to retain the layout.";
        });
    }
    public void RegenerateSelectedSite()
    {
        Run(() => { if (view.Models.Selected is { } m && BuildingDocument.IsBuilding(m.ModelPath)) RegenerateSite(m); });
    }
    private bool updatingSite;
    public void RegenerateSite(WorldModelInstance model)
    {
        if(updatingSite) return;
        updatingSite=true;
        try { RegenerateSiteCore(model); } finally { updatingSite=false; }
    }
    private void RegenerateSiteCore(WorldModelInstance model)
    {
        var b=BuildingDocument.Read(model.ModelPath);
        if (!b.Site.Enabled) { StreetPathGeneration.Regenerate(view.Paths,Array.Empty<WorldPathDefinition>(),model.InstanceId); return; }
        if (b.Site.Enabled && b.Site.AutoSize && b.Site.BoundLotWidth > 0 && b.Site.BoundLotDepth > 0 && Math.Abs(model.ScaleX)>.001 && Math.Abs(model.ScaleY)>.001)
        {
            double w=b.Site.BoundLotWidth/Math.Abs(model.ScaleX), d=b.Site.BoundLotDepth/Math.Abs(model.ScaleY);
            if (Math.Abs(w-b.Site.LotWidth)>.001 || Math.Abs(d-b.Site.LotDepth)>.001)
            {
                b.Site.LotWidth=w; b.Site.LotDepth=d;
                view.Models.ReplaceAsset(model.InstanceId,BuildingDocument.Encode(b));
            }
        }
        var paths=BuildingSiteLayout.Generate(b,model.InstanceId,view.Models.GetControl(model.InstanceId).Transform);
        // Connect the driveway to the nearest actual vehicle lane, including curved/rotated streets.
        var vehicle = new List<Point3D>();
        foreach(var street in view.Models.Items.Where(m=>StreetDocument.IsStreet(m.ModelPath)))
            foreach(var lane in StreetPathGeneration.Generate(StreetDocument.Read(street.ModelPath),street.InstanceId,view.Models.GetControl(street.InstanceId).Transform).Where(p=>p.StreetPathKey.Contains(":lane:")))
                for(int i=1;i<lane.Points.Count;i++)
                {
                    var a=lane.Points[i-1].Position; var c=lane.Points[i].Position;
                    var delta=c-a;
                    var gate=paths.FirstOrDefault(p=>p.Name=="Driveway entrance")?.Points.FirstOrDefault()?.Position;
                    if(gate is not { } g || delta.LengthSquared<.000001) continue;
                    double t=Math.Clamp(Vector3D.DotProduct(g-a,delta)/delta.LengthSquared,0,1);
                    vehicle.Add(a+delta*t);
                }
        var entrance=paths.FirstOrDefault(p=>p.Name=="Driveway entrance");
        var exit=paths.FirstOrDefault(p=>p.Name=="Driveway exit");
        if(entrance is not null && exit is not null && vehicle.Count>0)
        {
            var gate=entrance.Points[0].Position;
            var road=vehicle.MinBy(p=>(p-gate).LengthSquared);
            if((road-gate).Length>.001)
            {
                entrance.Points.Insert(0,StreetLayout.Point(road));
                exit.Points.Add(StreetLayout.Point(road));
            }
        }
        WorldPathPoint? localRoad=null;
        if(entrance is not null && vehicle.Count>0)
        {
            var inverse=view.Models.GetControl(model.InstanceId).Transform.Value;
            if(inverse.HasInverse) { inverse.Invert(); localRoad=StreetLayout.Point(inverse.Transform(entrance.Points[0].Position)); }
        }
        if ((b.Site.RoadConnectionLocal is null) != (localRoad is null) || localRoad is not null && b.Site.RoadConnectionLocal is not null && (localRoad.Position-b.Site.RoadConnectionLocal.Position).Length>.001)
        {
            b.Site.RoadConnectionLocal=localRoad;
            view.Models.ReplaceAsset(model.InstanceId,BuildingDocument.Encode(b));
        }
        foreach(var pedestrian in paths.Where(p=>p.Name.StartsWith("Pedestrian entrance ")))
        {
            var start=pedestrian.Points[0].Position;
            var candidates=new List<Point3D>();
            foreach(var street in view.Models.Items.Where(m=>StreetDocument.IsStreet(m.ModelPath)))
                foreach(var sidewalk in StreetPathGeneration.Generate(StreetDocument.Read(street.ModelPath),street.InstanceId,view.Models.GetControl(street.InstanceId).Transform).Where(p=>p.StreetPathKey.Contains(":walk:")))
                    for(int i=1;i<sidewalk.Points.Count;i++)
                    {
                        var a=sidewalk.Points[i-1].Position; var delta=sidewalk.Points[i].Position-a;
                        if(delta.LengthSquared>.000001) candidates.Add(a+delta*Math.Clamp(Vector3D.DotProduct(start-a,delta)/delta.LengthSquared,0,1));
                    }
            if(candidates.Count>0)
            {
                var sidewalk=candidates.MinBy(p=>(p-start).LengthSquared);
                if((sidewalk-start).Length>.001) pedestrian.Points.Insert(0,StreetLayout.Point(sidewalk));
            }
        }
        foreach(var path in paths) WorldSurfacePathDrawing.LiftAboveLots(path,view.Models);
        foreach(var path in paths) path.StreetGeneratedFingerprint=StreetPathGeneration.Fingerprint(path);
        StreetPathGeneration.Regenerate(view.Paths,paths,model.InstanceId);
    }
    public void UpdateMenu(ContextMenu menu)
    {
        bool building = view.Models.Selected is { } selected && BuildingDocument.IsBuilding(selected.ModelPath);
        foreach (var item in menu.Items.OfType<MenuItem>().Where(item => item.Tag as string == "Building"))
        {
            item.Visibility = building ? Visibility.Visible : Visibility.Collapsed;
        }
    }
    private void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or InvalidOperationException or System.Text.Json.JsonException or FormatException or NotSupportedException)
        {
            view.Diagnostics.Report(exception, "Building operation");
        }
    }
}

