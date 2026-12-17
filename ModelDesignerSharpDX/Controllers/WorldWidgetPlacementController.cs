using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class WorldWidgetPlacementController
{
    private readonly ModelWorldSharpDXUC view;
    public WorldWidgetPlacementController(ModelWorldSharpDXUC view)
    {
        this.view = view;
    }
    public WorldModelInstance AddConveyor()
    {
        var instance = Add(new WorldModelInstance
        {
            Name = "Conveyor",
            ModelPath = ConveyorWithRollers.AssetReference,
            SourceYUp = false
        }, 20);
        view.OwnedPaths.Add(instance);
        view.PathInteractions.Refresh();
        return instance;
    }
    public WorldModelInstance Add(WorldModelInstance instance, double preferredFeet)
    {
        view.Playback.Stop();
        var selected = view.Models.Selected;
        var nativeBuildings=view.Models.Items.Where(m=>view.Models.GetControl(m.InstanceId).Asset?.Model is Building3D).ToArray();
        var parent=selected;
        while(parent is not null && view.Models.GetControl(parent.InstanceId).Asset?.Model is not Building3D)
            parent=parent.ParentInstanceId==Guid.Empty?null:view.Models.Items.FirstOrDefault(m=>m.InstanceId==parent.ParentInstanceId);
        parent ??= nativeBuildings.Length==1?nativeBuildings[0]:null;
        if(parent is not null) return AddInside(instance,preferredFeet,parent);
        var root = selected is not null && view.Models.GetControl(selected.InstanceId).Asset?.Model is Building3D
            ? view.Models.GetControl(selected.InstanceId) : (GroupModel3D)view.Designer.FindName("SceneRoot");
        var building = nativeBuildings.Length>0 ? default : FindBuilding(root, Matrix3D.Identity).FirstOrDefault();
        var floor = new Point3D(0, 0, 0);
        if (building.Building is not null)
        {
            var data = building.Building.Definition;
            floor = building.Transform.Transform(new Point3D(0, 0, Math.Max(.01, data.FoundationHeight) + .02));
            var axis = building.Transform.Transform(new Vector3D(1, 0, 0));
            instance.RotationZ = Math.Atan2(axis.Y, axis.X) * 180 / Math.PI;
        }
        view.Models.Add(instance);
        var control = view.Models.GetControl(instance.InstanceId);
        double extent = Math.Max(control.LocalBounds.SizeX, Math.Max(control.LocalBounds.SizeY, control.LocalBounds.SizeZ));
        double scale = preferredFeet / Math.Max(.001, extent);
        instance.ScaleX = scale;
        instance.ScaleY = scale;
        instance.ScaleZ = scale;
        if (building.Building is not null)
        {
            var data = building.Building.Definition;
            double availableX = Math.Max(.1, data.Width - 2 * data.WallThickness - 2) * building.Transform.Transform(new Vector3D(1, 0, 0)).Length;
            double availableY = Math.Max(.1, data.Depth - 2 * data.WallThickness - 2) * building.Transform.Transform(new Vector3D(0, 1, 0)).Length;
            double availableZ = data.Height * building.Transform.Transform(new Vector3D(0, 0, 1)).Length;
            // Fit in the building's local axes before translation, including the legs and rails.
            double shrink = Math.Min(1, Math.Min(availableX / (control.LocalBounds.SizeX * instance.ScaleX), Math.Min(availableY / (control.LocalBounds.SizeY * instance.ScaleY), availableZ * .8 / (control.LocalBounds.SizeZ * instance.ScaleZ))));
            instance.ScaleX *= shrink;
            instance.ScaleY *= shrink;
            instance.ScaleZ *= shrink;
        }
        var bounds = control.WorldBounds;
        instance.X += floor.X - bounds.X - bounds.SizeX / 2;
        instance.Y += floor.Y - bounds.Y - bounds.SizeY / 2;
        instance.Z += floor.Z - bounds.Z;
        view.WorldToolsPopup.IsOpen = false;
        bounds = control.WorldBounds;
        view.WorldStatusText.Text = instance.Name + " added" + (building.Building is null ? "" : " on the building floor") + ". Size: " + (control.LocalBounds.SizeX * instance.ScaleX).ToString("0.##") + " ft long. Selected for moving and resizing.";
        return instance;
    }
    private WorldModelInstance AddInside(WorldModelInstance instance,double preferredFeet,WorldModelInstance parent)
    {
        var parentControl=view.Models.GetControl(parent.InstanceId);
        var building=((Building3D)parentControl.Asset!.Model).Definition;
        view.Models.Add(instance);
        var control=view.Models.GetControl(instance.InstanceId);var bounds=control.LocalBounds;var pivot=control.Pivot;
        double extent=Math.Max(.001,Math.Max(bounds.SizeX,Math.Max(bounds.SizeY,bounds.SizeZ)));
        double size=preferredFeet/extent;
        var transform=parentControl.Transform.Value;
        instance.ScaleX=size/Math.Max(.001,transform.Transform(new Vector3D(1,0,0)).Length);
        instance.ScaleY=size/Math.Max(.001,transform.Transform(new Vector3D(0,1,0)).Length);
        instance.ScaleZ=size/Math.Max(.001,transform.Transform(new Vector3D(0,0,1)).Length);
        double shrink=Math.Min(1,Math.Min((building.Width-2*building.WallThickness-2)/Math.Max(.001,bounds.SizeX*instance.ScaleX),Math.Min((building.Depth-2*building.WallThickness-2)/Math.Max(.001,bounds.SizeY*instance.ScaleY),building.Height*.8/Math.Max(.001,bounds.SizeZ*instance.ScaleZ))));
        shrink=Math.Max(.000001,shrink);instance.ScaleX*=shrink;instance.ScaleY*=shrink;instance.ScaleZ*=shrink;
        instance.RotationX=instance.RotationY=instance.RotationZ=0;
        instance.X=-pivot.X-(bounds.X+bounds.SizeX/2-pivot.X)*instance.ScaleX;
        instance.Y=-pivot.Y-(bounds.Y+bounds.SizeY/2-pivot.Y)*instance.ScaleY;
        instance.Z=Math.Max(.01,building.FoundationHeight)+.02-pivot.Z-(bounds.Z-pivot.Z)*instance.ScaleZ;
        instance.AttachmentTransform=Array.Empty<double>();
        view.Models.Attach(instance.InstanceId,parent.InstanceId,false);
        view.WorldToolsPopup.IsOpen=false;
        view.WorldStatusText.Text=instance.Name+" placed on the floor inside "+parent.Name+" and attached to the building.";
        return instance;
    }
    public static void SnapToFloor(ModelWorld world,Guid childId,Guid buildingId)
    {
        var child=world.GetControl(childId);var parent=world.GetControl(buildingId);
        if(parent.Asset?.Model is not Building3D building || !parent.Transform.Value.HasInverse)return;
        var bounds=child.LocalBounds;var bottom=child.Transform.Transform(new Point3D(bounds.X+bounds.SizeX/2,bounds.Y+bounds.SizeY/2,bounds.Z));
        var inverse=parent.Transform.Value;inverse.Invert();var local=inverse.Transform(bottom);
        var target=parent.Transform.Transform(new Point3D(local.X,local.Y,Math.Max(.01,building.Definition.FoundationHeight)+.02));
        var frame=child.AttachmentFrame;if(!frame.HasInverse)return;frame.Invert();var delta=frame.Transform(target-bottom);
        child.Definition.X+=delta.X;child.Definition.Y+=delta.Y;child.Definition.Z+=delta.Z;
    }
    private static IEnumerable<(Building3D Building, Matrix3D Transform)> FindBuilding(GroupModel3D group, Matrix3D parent)
    {
        if (group.Visibility != Visibility.Visible)
        {
            yield break;
        }
        var transform = Matrix3D.Multiply(group.Transform.Value, parent);
        if (group is Building3D building)
        {
            yield return (building, transform);
            yield break;
        }
        foreach (var child in group.Children.OfType<GroupModel3D>())
        {
            foreach (var entry in FindBuilding(child, transform))
            {
                yield return entry;
            }
        }
    }
}

