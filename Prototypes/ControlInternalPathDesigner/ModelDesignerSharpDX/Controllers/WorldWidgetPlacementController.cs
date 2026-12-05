using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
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
        var root = selected is not null && view.Models.GetControl(selected.InstanceId).Asset?.Model is Building3D
            ? view.Models.GetControl(selected.InstanceId) : (GroupModel3D)view.Designer.FindName("SceneRoot");
        var building = FindBuilding(root, Matrix3D.Identity).FirstOrDefault();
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
