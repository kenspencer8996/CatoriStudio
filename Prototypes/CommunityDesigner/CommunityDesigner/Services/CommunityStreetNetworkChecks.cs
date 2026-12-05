using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using CommunityDesigner.Views;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityStreetNetworkChecks
{
    public static void Run(CommunityDesignerWindow view, List<string> results)
    {
        var world = view.CommunitySurface;
        var controller = view.Controller;
        controller.Files.Restore(CommunityLayoutGenerator.Generate(new CommunityGenerationOptions()).ToDocument());
        Check(view.EdgeStreetSelector.Items.Count == 6, "Generated edge segments are individually listed in the edge street selector", results);
        var original = world.Models.Items.ToDictionary(m => m.InstanceId, m => (m.ModelPath, m.X, m.Y, m.RotationZ));
        world.Paths.Items.Clear();
        controller.Connections.Restore(Array.Empty<CommunityConnection>());
        Check(controller.Routes.AddAll() && world.Paths.Items.Count > 0 && controller.Connections.Connections.Count == 16, "All-street path operation restores missing routes and automatically connects adjoining streets", results);
        Check(world.FindName("WorldPathsPanel") is FrameworkElement panel && panel.Visibility == Visibility.Visible, "All-street path button opens the existing path editor for inspection", results);
        var path = world.Paths.Items.First(p => p.Color == "DeepSkyBlue");
        path.Points[1].Y += 2;
        path.Keyframes.Add(new WorldPathKeyframe { PositionPercent = 25, Duration = 1 });
        string edited = WorldPathSerialization.Write(new[] { path });
        int count = world.Paths.Items.Count;
        var ids = world.Paths.Items.Select(p => p.PathId).ToHashSet();
        var unchanged = world.Paths.Items.First(p => p.PathId != path.PathId);
        var firstPoint = unchanged.Points[0];
        Check(controller.Routes.AddAll() && controller.Routes.AddAll() && count == world.Paths.Items.Count && ids.SetEquals(world.Paths.Items.Select(p => p.PathId)), "Repeated path generation preserves route identities and adds no duplicates", results);
        Check(WorldPathSerialization.Write(new[] { world.Paths.Items.Single(p => p.PathId == path.PathId) }) == edited, "All-street path generation preserves edited coordinates and keyframes", results);
        Check(ReferenceEquals(unchanged.Points[0], firstPoint), "Already-current path points are retained without repeated redraws", results);
        Check(controller.Perimeter.Add(), "Outside streets button adds a connected perimeter", results);
        Check(original.All(entry => world.Models.Items.Any(m => m.InstanceId == entry.Key && (m.ModelPath, m.X, m.Y, m.RotationZ) == entry.Value)), "Outside streets preserve every existing component and transform", results);
        var outside = world.Models.Items.Where(CommunityStreetRoles.IsOutside).ToArray();
        Check(outside.Select(m => m.Name).Distinct().Count() == outside.Length, "Outside components have distinct names in the selection list", results);
        Check(outside.Count(m => StreetDocument.Read(m.ModelPath).Name == "Outside corner") == 4 && outside.Count(m => StreetDocument.Read(m.ModelPath).Name == "Outside T-junction") == 8, "Perimeter contains four native corners and eight native street entrances", results);
        Check(controller.Connections.Endpoints().All(controller.Connections.Occupied), "Perimeter and original streets have no unconnected component endpoints", results);
        Check(Connected(view), "Original community and outside streets form a single connected network", results);
        var owners = world.Models.Items.Select(m => m.InstanceId).Concat(controller.Connections.Connections.Select(c => c.Id)).ToHashSet();
        Check(world.Paths.Items.All(p => p.StreetInstanceId is null || owners.Contains(p.StreetInstanceId.Value)), "All perimeter routes retain valid component or connection ownership", results);
        Check(NoOverlap(view), "Perimeter segments, junctions, existing streets and industrial lots do not overlap", results);
        Check(WorldPathSerialization.Write(new[] { world.Paths.Items.Single(p => p.PathId == path.PathId) }) == edited, "Adding outside streets preserves authored routes and keyframes", results);
        int modelCount = world.Models.Items.Count;
        int pathCount = world.Paths.Items.Count;
        Check(!controller.Perimeter.Add() && world.Models.Items.Count == modelCount && world.Paths.Items.Count == pathCount, "Repeated outside-street clicks do not add a second perimeter", results);
        string network = controller.Files.Capture();
        int connections = controller.Connections.Connections.Count;
        controller.Files.Restore(network);
        Check(controller.Connections.Connections.Count == connections && world.Models.Items.Count(CommunityStreetRoles.IsOutside) == outside.Length && Connected(view), "Perimeter roles, routes and connections survive save/reopen", results);
        var edge = world.Models.Items.First(m => CommunityStreetRoles.IsEdge(m) && !CommunityStreetRoles.IsOutside(m));
        view.EdgeStreetSelector.SelectedItem = edge;
        Check(world.Models.Selected == edge && view.StreetPropertiesPanel.Visibility == Visibility.Visible, "Selecting an edge from the list selects the normal editable street", results);
        edge.Name = "Renamed edge";
        controller.Files.Restore(controller.Files.Capture());
        Check(view.EdgeStreetSelector.Items.Cast<WorldModelInstance>().Any(m => m.Name == "Renamed edge"), "Edge street classification survives renaming and persistence", results);
        int before = world.Models.Items.Count;
        controller.EdgeStreets.Begin();
        Check(controller.EdgeStreets.IsPlacing && world.Cursor == Cursors.Cross, "Add Edge Street switches the surface to crosshair placement", results);
        controller.EdgeStreets.Cancel();
        Check(!controller.EdgeStreets.IsPlacing && world.Models.Items.Count == before, "Canceling edge placement inserts nothing", results);
        var added = controller.EdgeStreets.Place(new Point3D(2200, 0, 0));
        Check(CommunityStreetRoles.IsEdge(added) && world.Models.Selected == added && view.EdgeStreetSelector.SelectedItem == added && added.X == 2200, "An edge street can be added at the requested point and selected for editing", results);
        var street = (StreetDefinition)view.ComponentArmList.SelectedItem;
        street.ShoulderWidth = 4;
        Check(controller.Editing.Apply() && StreetDocument.Read(added.ModelPath).Streets.Single().ShoulderWidth == 4, "Added edge streets use existing dimensions and geometry editing", results);
        controller.Editing.Delete();
        Check(!view.EdgeStreetSelector.Items.Cast<WorldModelInstance>().Any(m => m.InstanceId == added.InstanceId), "Deleting an edge street updates the selector", results);
        EmptyAndManual(view, results);
    }
    private static void EmptyAndManual(CommunityDesignerWindow view, List<string> results)
    {
        var controller = view.Controller;
        var world = view.CommunitySurface;
        controller.Files.Restore(WorldSceneState.Empty);
        Check(!controller.Perimeter.Add() && world.Models.Items.Count == 0, "Empty designs reject outside streets without modification", results);
        var a = controller.Place("Straight street", new Point3D(0, 0, 0));
        var b = controller.Place("Straight street", new Point3D(300, 0, 0));
        var gap = controller.Place("Straight street", new Point3D(625, 0, 0));
        Check(controller.Routes.AddAll() && controller.Connections.Connections.Count == 1 && gap.X == 625 && b.X == 300, "Manual adjoining streets auto-connect while gaps preserve their geometry", results);
        var legacy = StreetPresets.Create("Straight street");
        legacy.Streets[0].Name = "Edge street 99";
        Check(CommunityStreetRoles.IsEdge(new WorldModelInstance { ModelPath = StreetDocument.Encode(legacy) }), "Previously saved edge streets remain selectable without new role metadata", results);
        controller.Files.Restore(CommunityLayoutGenerator.Generate(new CommunityGenerationOptions("Single road", 1, 0, 0)).ToDocument());
        Check(controller.Perimeter.Add() && controller.Connections.Endpoints().All(controller.Connections.Occupied) && Connected(view), "A single-road layout joins a complete outside perimeter", results);
    }
    private static bool Connected(CommunityDesignerWindow view)
    {
        var ids = view.CommunitySurface.Models.Items.Where(m => StreetDocument.IsStreet(m.ModelPath)).Select(m => m.InstanceId).ToHashSet();
        var reached = new HashSet<Guid> { ids.First() };
        int count;
        do
        {
            count = reached.Count;
            foreach (var link in view.Controller.Connections.Connections)
            {
                if (reached.Contains(link.FromInstanceId) || reached.Contains(link.ToInstanceId))
                {
                    reached.Add(link.FromInstanceId);
                    reached.Add(link.ToInstanceId);
                }
            }
        }
        while (reached.Count != count);
        return reached.SetEquals(ids);
    }
    private static bool NoOverlap(CommunityDesignerWindow view)
    {
        var bounds = view.CommunitySurface.Models.Items.Select(m => view.CommunitySurface.Models.GetControl(m.InstanceId).WorldBounds).ToArray();
        for (int i = 0; i < bounds.Length; i++)
        {
            var a = bounds[i];
            foreach (var b in bounds.Skip(i + 1))
            {
                if (Math.Min(a.X + a.SizeX, b.X + b.SizeX) - Math.Max(a.X, b.X) > .1 && Math.Min(a.Y + a.SizeY, b.Y + b.SizeY) - Math.Max(a.Y, b.Y) > .1)
                {
                    return false;
                }
            }
        }
        return true;
    }
    private static void Check(bool condition, string name, List<string> results)
    {
        if (!condition)
        {
            throw new InvalidOperationException("FAIL: " + name);
        }
        results.Add("PASS: " + name);
        System.IO.File.WriteAllLines("community-designer-checks.log", results);
    }
}
