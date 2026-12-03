using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Services;
using StreetDesignerVisual.Views;
namespace StreetDesignerVisual.Services;
public static class PrototypeChecks
{
    public static int Run()
    {
        var results = new List<string>();
        StreetNetworkWindow? view = null;
        try
        {
            foreach (var item in StreetToolboxCatalog.Items)
            {
                Check(Application.GetResourceStream(new Uri("/StreetDesignerVisual;component" + item.Icon, UriKind.Relative)) is not null, "PNG resource: " + item.Label, results);
                var block = StreetPresets.Create(item.Preset);
                StreetValidation.Validate(block);
                Check(block.Streets.Count > 0, "Supported preset: " + item.Preset, results);
            }
            view = new StreetNetworkWindow();
            var first = view.Controller.Place("Straight street", new Point3D(10, 20, 0));
            var second = view.Controller.Place("Straight street", new Point3D(400, 20, 0));
            Check(first.InstanceId != second.InstanceId, "Repeated placements have independent instance IDs", results);
            var a = StreetDocument.Read(first.ModelPath);
            var b = StreetDocument.Read(second.ModelPath);
            Check(a.Id != b.Id && a.Streets[0].Id != b.Streets[0].Id, "Repeated placements have independent definition IDs", results);
            Check(view.NetworkSurface.Models.Selected == second, "Placed component is selected", results);
            var paths = view.NetworkSurface.Paths.Items.Where(p => p.StreetInstanceId == first.InstanceId).ToArray();
            Check(paths.Any(p => p.Name.Contains("lane", StringComparison.OrdinalIgnoreCase)), "Vehicle routes generated", results);
            Check(paths.Any(p => p.Name.Contains("sidewalk", StringComparison.OrdinalIgnoreCase)), "Pedestrian routes generated", results);
            var before = paths[0].Points[0].Position;
            first.X += 25;
            Check(Math.Abs(paths[0].Points[0].X - before.X - 25) < 0.001, "Existing transform synchronizes owned paths", results);
            Check(second.X == 400, "Moving one component leaves another unchanged", results);
            var intersection = view.Controller.Place("Intersection", new Point3D(-300, 200, 0));
            Check(StreetDocument.Read(intersection.ModelPath).Streets.Count == 4, "Intersection remains a single selectable component with four arms", results);
            Check(view.InstanceProperties.DataContext == intersection && view.ComponentArmList.Items.Count == 4, "Selection displays component transform and arm properties", results);
            view.ComponentArmList.SelectedIndex = 0;
            var arm = (ModelDesignerSharpDX.Models.StreetDefinition)view.ComponentArmList.SelectedItem;
            arm.ShoulderWidth = 4;
            Check(view.Controller.Editing.Apply(), "Inline property changes apply through existing geometry engine", results);
            Check(StreetDocument.Read(intersection.ModelPath).Streets[0].ShoulderWidth == 4, "Edited properties stored on selected component", results);
            Check(StreetDocument.Read(second.ModelPath).Streets[0].ShoulderWidth != 4, "Property edits leave unrelated component unchanged", results);
            var copy = view.Controller.Editing.Duplicate()!;
            Check(copy.InstanceId != intersection.InstanceId, "Duplicate creates independent component", results);
            var owned = view.NetworkSurface.Paths.Items.Where(p => p.StreetInstanceId == copy.InstanceId).Select(p => p.PathId).ToHashSet();
            view.NetworkSurface.Paths.Items.First(p => owned.Contains(p.PathId)).Points[0].X += 1;
            var unrelated = view.NetworkSurface.Paths.Items.Where(p => p.StreetInstanceId == second.InstanceId).Select(p => p.PathId).ToHashSet();
            view.Controller.Editing.Delete();
            Check(!view.NetworkSurface.Models.Items.Contains(copy), "Delete removes selected component", results);
            Check(!view.NetworkSurface.Paths.Items.Any(p => owned.Contains(p.PathId)), "Delete removes all owned routes including edited paths", results);
            Check(unrelated.All(id => view.NetworkSurface.Paths.Items.Any(p => p.PathId == id)), "Delete preserves unrelated component paths", results);
            var junction = view.Controller.Place("Intersection", new Point3D(4000, 2000, 0));
            var approach = view.Controller.Place("Straight street", new Point3D(5500, 2000, 0));
            var target = StreetEndpointGeometry.Read(view.NetworkSurface, junction).OrderByDescending(p => p.Position.X).First();
            var source = StreetEndpointGeometry.Read(view.NetworkSurface, approach).First();
            var offset = target.Position - source.Position + target.Outward * 20;
            approach.X += offset.X;
            approach.Y += offset.Y;
            Check(view.Controller.Connections.Candidate(approach.InstanceId) is not null, "Nearby compatible endpoints produce a snap candidate", results);
            var keyedPath = view.NetworkSurface.Paths.Items.First(p => p.StreetInstanceId == approach.InstanceId);
            keyedPath.Keyframes.Add(new ModelDesignerSharpDX.Models.WorldPathKeyframe { PositionPercent = 50, Duration = 1 });
            var pathIdentity = keyedPath.PathId;
            Check(view.Controller.Connections.Snap(approach.InstanceId), "Straight street snaps to intersection", results);
            var link = view.Controller.Connections.Connections.Single();
            var matched = StreetEndpointGeometry.Read(view.NetworkSurface, approach).Single(p => p.StreetId == link.FromStreetId && p.End == link.FromEnd);
            Check((matched.Position - target.Position).Length < 0.001, "Snapping aligns endpoints in world coordinates", results);
            Check(System.Windows.Media.Media3D.Vector3D.DotProduct(matched.Outward, target.Outward) < -0.999, "Snapping aligns endpoint orientations", results);
            Check(keyedPath.PathId == pathIdentity && keyedPath.Keyframes.Count == 1, "Snapping preserves associated path IDs and keyframes", results);
            view.Controller.Connections.Disconnect(approach.InstanceId);
            Check(view.Controller.Connections.Connections.Count == 0, "Explicit disconnect removes connection references", results);
            view.Controller.Connections.Enabled = false;
            Check(!view.Controller.Connections.Snap(approach.InstanceId), "Disabled snapping leaves geometry untouched", results);
            view.Controller.Connections.Enabled = true;
            Check(view.Controller.Connections.Snap(approach.InstanceId), "Disconnected compatible endpoint can reconnect", results);
            view.NetworkSurface.Models.Select(approach);
            view.Controller.Editing.Delete();
            Check(view.Controller.Connections.Connections.Count == 0, "Deleting a connected component removes references", results);
            results.Add("PASS: Initial toolbox and placement checks completed.");
            File.WriteAllLines("prototype-checks.log", results);
            return 0;
        }
        catch (Exception error)
        {
            results.Add(error.ToString());
            File.WriteAllLines("prototype-checks.log", results);
            return 1;
        }
        finally
        {
            view?.Controller.Dispose();
            view?.NetworkSurface.Dispose();
        }
    }
    private static void Check(bool condition, string name, List<string> results)
    {
        if (!condition)
        {
            throw new InvalidOperationException("FAIL: " + name);
        }
        results.Add("PASS: " + name);
    }
}
