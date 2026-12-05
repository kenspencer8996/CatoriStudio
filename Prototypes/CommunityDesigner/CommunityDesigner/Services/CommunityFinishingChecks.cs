using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using CommunityDesigner.Views;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityFinishingChecks
{
    public static void Run(CommunityDesignerWindow view, List<string> results)
    {
        Spacing(view, results);
        Intersections(view, results);
        Buildings(view, results);
        CommunityLotUseChecks.Run(view, results);
    }
    private static void Spacing(CommunityDesignerWindow view, List<string> results)
    {
        var spacing = new CommunityStreetSpacing(true, 600, 800, 100, -200);
        var plan = CommunityLayoutGenerator.Generate(new CommunityGenerationOptions("Spaced", 3, 2, 1) { Spacing = spacing });
        Check(plan.Streets.Where(s => s.IsJunction).Select(s => s.Instance.Y).Distinct().Order().SequenceEqual(new[] { -500d, 100d, 700d }), "Even spacing sets cross-street row gaps and center", results);
        Check(plan.Streets.Where(s => s.IsJunction).Select(s => s.Instance.X).Distinct().Order().SequenceEqual(new[] { -600d, 200d }), "Even spacing sets independent edge-street column gaps and center", results);
        var specific = new CommunityStreetSpacing(false, RowPositions: "-350;450", ColumnPositions: "-900;100;850");
        var exact = CommunityLayoutGenerator.Generate(new CommunityGenerationOptions("Specific", 2, 3, 0) { Spacing = specific });
        Check(exact.Streets.Count(s => s.IsJunction && s.Instance.X == 100 && s.Instance.Y == 450) == 1, "Specific row Y and column X positions place native junctions exactly", results);
        foreach (var invalid in new[] { new CommunityStreetSpacing(true, RowGap: 180), new CommunityStreetSpacing(false, RowPositions: "0;100", ColumnPositions: "0;480"), new CommunityStreetSpacing(false, RowPositions: "NaN;500", ColumnPositions: "0;480"), new CommunityStreetSpacing(false, RowPositions: "0", ColumnPositions: "0;480") })
        {
            bool rejected = false;
            try
            {
                CommunityLayoutGenerator.Generate(new CommunityGenerationOptions { Spacing = invalid });
            }
            catch (ArgumentException)
            {
                rejected = true;
            }
            Check(rejected, "Invalid spacing is rejected: " + invalid, results);
        }
        view.Controller.Files.Restore(CommunityLayoutGenerator.Generate(new CommunityGenerationOptions()).ToDocument());
        var world = view.CommunitySurface;
        var authored = world.Paths.Items.First(p => p.Color == "DeepSkyBlue");
        authored.Keyframes.Add(new WorldPathKeyframe { PositionPercent = 25, Duration = 1 });
        var modelIds = world.Models.Items.Select(m => m.InstanceId).Order().ToArray();
        var pathIds = world.Paths.Items.Select(p => p.PathId).Order().ToArray();
        string before = view.Controller.Files.Capture();
        var dialog = new StreetSpacingDialog(view);
        try
        {
            dialog.ExistingSpacingEditor.RowGapInput.Text = "650";
            dialog.ExistingSpacingEditor.ColumnGapInput.Text = "800";
            Check(dialog.Controller.Apply() && view.Controller.Files.Capture() == before, "Existing spacing Apply previews without changing the original scene", results);
            Check(dialog.Controller.Apply() && dialog.SpacingPreview.Models.Items.Count == world.Models.Items.Count, "Repeated spacing Apply replaces its preview", results);
            dialog.Controller.Cancel();
            Check(view.Controller.Files.Capture() == before, "Cancel discards spacing changes including routes and camera", results);
        }
        finally
        {
            dialog.Controller.Dispose();
        }
        var accepted = new StreetSpacingDialog(view);
        try
        {
            accepted.ExistingSpacingEditor.RowGapInput.Text = "650";
            accepted.ExistingSpacingEditor.ColumnGapInput.Text = "800";
            Check(accepted.Controller.Accept(), "Existing layout accepts new even street spacing", results);
            Check(modelIds.SequenceEqual(world.Models.Items.Select(m => m.InstanceId).Order()) && pathIds.SequenceEqual(world.Paths.Items.Select(p => p.PathId).Order()), "Spacing preserves component and route identities", results);
            Check(view.Controller.Connections.Connections.Count == 16 && world.Paths.Items.Single(p => p.PathId == authored.PathId).Keyframes.Count == 1, "Spacing preserves native connections and authored keyframes", results);
            var captured = CommunitySceneSnapshots.Capture(view);
            Check(CommunitySpacingAxes.Read(captured, true).SequenceEqual(new[] { -325d, 325d }) && CommunitySpacingAxes.Read(captured, false).SequenceEqual(new[] { -400d, 400d }), "Accepted row and column positions match requested even spacing", results);
            view.Controller.Files.Restore(view.Controller.Files.Capture());
            Check(CommunitySpacingAxes.Read(CommunitySceneSnapshots.Capture(view), true).SequenceEqual(new[] { -325d, 325d }), "Spacing survives scene persistence", results);
        }
        finally
        {
            accepted.Controller.Dispose();
            accepted.Close();
        }
        var explicitDialog = new StreetSpacingDialog(view);
        try
        {
            explicitDialog.ExistingSpacingEditor.SpecificStreetPositionsRadio.IsChecked = true;
            explicitDialog.ExistingSpacingEditor.Controller.Rows[0].Position = -500;
            explicitDialog.ExistingSpacingEditor.Controller.Rows[1].Position = 650;
            explicitDialog.ExistingSpacingEditor.Controller.Columns[0].Position = -750;
            explicitDialog.ExistingSpacingEditor.Controller.Columns[1].Position = 250;
            Check(explicitDialog.Controller.Accept() && CommunitySpacingAxes.Read(CommunitySceneSnapshots.Capture(view), true).SequenceEqual(new[] { -500d, 650d }), "Specific existing row positions are accepted exactly", results);
            Check(CommunitySpacingAxes.Read(CommunitySceneSnapshots.Capture(view), false).SequenceEqual(new[] { -750d, 250d }), "Specific existing column positions are accepted exactly", results);
        }
        finally
        {
            explicitDialog.Controller.Dispose();
            explicitDialog.Close();
        }
        var obstruction = new WorldModelInstance { Name = "Spacing obstruction", SourceYUp = false, X = -250, Y = 75, ModelPath = IndustrialLotDocument.Encode(new IndustrialLotDefinition { Width = 50, Depth = 160 }) };
        world.Models.Add(obstruction);
        string obstructedSource = view.Controller.Files.Capture();
        var rejectedDialog = new StreetSpacingDialog(view);
        try
        {
            rejectedDialog.ExistingSpacingEditor.RowGapInput.Text = "190";
            Check(!rejectedDialog.Controller.Apply() && view.Controller.Files.Capture() == obstructedSource, "Spacing that introduces a lot/street overlap is rejected without changing the source", results);
            var previewRows = rejectedDialog.SpacingPreview.Models.Items.Where(m => StreetDocument.IsStreet(m.ModelPath) && StreetDocument.Read(m.ModelPath).LayoutRole == "Cross").Select(m => m.Y).Distinct().Order();
            Check(previewRows.SequenceEqual(new[] { -500d, 650d }), "Rejected spacing restores the last valid preview geometry", results);
        }
        finally
        {
            rejectedDialog.Controller.Dispose();
            rejectedDialog.Close();
        }
        world.Models.Select(world.Models.Items.Single(m => m.InstanceId == obstruction.InstanceId));
        view.Controller.Editing.Delete();
    }
    private static void Intersections(CommunityDesignerWindow view, List<string> results)
    {
        view.Controller.Files.Restore(WorldSceneState.Empty);
        var road = view.Controller.Place("Straight street", new Point3D(0, 0, 0));
        road.RotationZ = 35;
        var authored = view.CommunitySurface.Paths.Items.First(p => p.StreetInstanceId == road.InstanceId);
        authored.Keyframes.Add(new WorldPathKeyframe { PositionPercent = 35, Duration = 2 });
        string authoredPoints = StreetPathGeneration.Fingerprint(authored);
        var junction = view.Controller.Place("T-intersection", new Point3D(0, 0, 0));
        var world = view.CommunitySurface;
        Check(world.Models.Items.Count == 3 && StreetDocument.Read(junction.ModelPath).Streets.Count == 3, "Dropping a T on a road replaces its span with two segments and a native T", results);
        Check(Math.Abs(junction.RotationZ - 35) < .001 && view.Controller.Connections.Connections.Count == 2, "Inserted T aligns with the rotated host and connects both road segments", results);
        Check(view.Controller.Connections.Endpoints().Count(e => e.InstanceId == junction.InstanceId && !view.Controller.Connections.Occupied(e)) == 1, "Inserted T leaves its branch available for manual extension", results);
        Check(world.Paths.Items.Any(p => p.StreetInstanceId == junction.InstanceId && p.Color == "DeepSkyBlue") && world.Paths.Items.Any(p => p.StreetInstanceId == junction.InstanceId && p.Color == "LimeGreen"), "Insertion generates normal vehicle and pedestrian junction paths", results);
        var retained = world.Paths.Items.Single(p => p.PathId == authored.PathId);
        Check(retained.StreetInstanceId is null && retained.Keyframes.Count == 1 && StreetPathGeneration.Fingerprint(retained) == authoredPoints, "Insertion retains authored full-length routes and keyframes as independent paths", results);
        view.Controller.Files.Restore(view.Controller.Files.Capture());
        Check(view.Controller.Connections.Connections.Count == 2, "Split road and junction connections survive save/reopen", results);
        world.Models.Select(world.Models.Items.Single(m => m.InstanceId == road.InstanceId));
        view.Controller.Editing.Delete();
        Check(world.Paths.Items.Any(p => p.PathId == authored.PathId && p.Keyframes.Count == 1), "Independent authored routes remain when an original split segment is deleted", results);
        view.Controller.Files.Restore(WorldSceneState.Empty);
        road = view.Controller.Place("Straight street", new Point3D());
        string before = view.Controller.Files.Capture();
        bool rejected = false;
        try
        {
            view.Controller.Place("T-intersection", new Point3D(140, 0, 0));
        }
        catch (ArgumentException)
        {
            rejected = true;
        }
        Check(rejected && before == view.Controller.Files.Capture(), "Too-close-to-end insertion leaves the source design unchanged", results);
        var four = view.Controller.Place("Intersection", new Point3D());
        Check(StreetDocument.Read(four.ModelPath).Streets.Count == 4 && view.Controller.Connections.Connections.Count == 2, "Four-way insertion also splits and connects the host road", results);
        view.Controller.Files.Restore(CommunityLayoutGenerator.Generate(new CommunityGenerationOptions("Insertion chain", 1, 1, 0)).ToDocument());
        foreach (var lot in view.CommunitySurface.Models.Items.Where(model => IndustrialLotDocument.IsLot(model.ModelPath)).ToArray())
        {
            view.CommunitySurface.Models.Remove(lot.InstanceId);
        }
        var host = view.CommunitySurface.Models.Items.First(m => StreetDocument.IsStreet(m.ModelPath) && StreetDocument.Read(m.ModelPath).Streets.Count == 1);
        var bounds = view.CommunitySurface.Models.GetControl(host.InstanceId).WorldBounds;
        var insert = view.Controller.Place("T-intersection", new Point3D(bounds.X + bounds.SizeX / 2, bounds.Y + bounds.SizeY / 2, 0));
        Check(view.Controller.Connections.Connections.Count == 6, "Insertion rewires existing end connections onto the correct split segment", results);
        view.Controller.Files.Restore(WorldSceneState.Empty);
        var curved = view.Controller.Place("Curved street", new Point3D());
        var controlPoint = view.CommunitySurface.Models.GetControl(curved.InstanceId).Transform.Transform(StreetDocument.Read(curved.ModelPath).Streets[0].Centerline.Points[1].Position);
        string curvedBefore = view.Controller.Files.Capture();
        bool curvedRejected = false;
        try
        {
            view.Controller.Place("T-intersection", controlPoint);
        }
        catch (ArgumentException)
        {
            curvedRejected = true;
        }
        Check(curvedRejected && curvedBefore == view.Controller.Files.Capture(), "Unsupported curved hosts are rejected instead of receiving overlapping standalone junctions", results);
        view.Controller.Files.Restore(WorldSceneState.Empty);
        var scaled = view.Controller.Place("Straight street", new Point3D());
        scaled.ScaleX = 2;
        string scaledBefore = view.Controller.Files.Capture();
        bool scaledRejected = false;
        try
        {
            view.Controller.Place("T-intersection", new Point3D());
        }
        catch (ArgumentException)
        {
            scaledRejected = true;
        }
        Check(scaledRejected && scaledBefore == view.Controller.Files.Capture(), "Unsupported scaled hosts remain unchanged", results);
    }
    private static void Buildings(CommunityDesignerWindow view, List<string> results)
    {
        var library = CommunityBuildingLibrary.Read();
        Check(library.Buildings.Count > 0 && library.Buildings.All(b => b.Definition is not null && !b.Bounds.IsEmpty), "StudioData building definitions load through the native building renderer", results);
        var house = library.Buildings.First(b => b.Definition is not null && CommunityHouseFurniture.IsHouse(b.Definition));
        var furniture = library.ReadFurniture();
        Check(furniture.Count > 0 && furniture.All(f => f.Path.StartsWith(CommunityBuildingLibrary.FurnitureDirectory, StringComparison.OrdinalIgnoreCase)), "Modern furniture assets load from the requested models folder", results);
        view.Controller.Files.Restore(CommunityLayoutGenerator.Generate(new CommunityGenerationOptions("Buildings", 2, 2, 2)).ToDocument());
        var source = CommunitySceneSnapshots.Capture(view);
        var lots = view.CommunitySurface.Models.Items.Where(m => IndustrialLotDocument.IsLot(m.ModelPath) && IndustrialLotDocument.Read(m.ModelPath).LotType == LotType.Residential).Take(2).Select(m => m.InstanceId).ToArray();
        var request = new CommunityBuildingRequest(house.Type, house, true);
        var plan = CommunityBuildingGenerator.Generate(source, request, library.Buildings, furniture, lots);
        Check(plan.Buildings == 2 && plan.Furniture > 0, "Typed building selection populates lots and adds furniture to houses", results);
        string json = SceneWorldDocument.Write(source.Document, SceneWorldDocument.ReadModels(source.Document).Concat(plan.Models), WorldPathSerialization.Read(SceneWorldDocument.ReadPaths(source.Document)));
        view.Controller.Files.Restore(json);
        var world = view.CommunitySurface;
        var buildings = world.Models.Items.Where(m => BuildingDocument.IsBuilding(m.ModelPath)).ToArray();
        Check(buildings.Length == 2 && buildings.All(b => lots.Contains(b.ParentInstanceId)), "Buildings attach to their street lots using existing parent transforms", results);
        Check(buildings.All(b => world.Models.Items.Any(m => m.ParentInstanceId == b.InstanceId)), "Furniture attaches to its own house", results);
        foreach (var building in buildings)
        {
            var lotBounds = world.Models.GetControl(building.ParentInstanceId).WorldBounds;
            var bounds = world.Models.GetControl(building.InstanceId).WorldBounds;
            Check(bounds.X >= lotBounds.X && bounds.X + bounds.SizeX <= lotBounds.X + lotBounds.SizeX && bounds.Y >= lotBounds.Y && bounds.Y + bounds.SizeY <= lotBounds.Y + lotBounds.SizeY, "Building footprint fits within its lot", results);
            Check(world.Models.Items.Where(m => m.ParentInstanceId == building.InstanceId).All(m => world.Models.GetControl(m.InstanceId).WorldBounds.Z >= bounds.Z && world.Models.GetControl(m.InstanceId).WorldBounds.SizeZ < bounds.SizeZ), "Furniture sits above the floor at normalized room scale", results);
        }
        var first = buildings[0];
        var child = world.Models.Items.First(m => m.ParentInstanceId == first.InstanceId);
        double x = world.Models.GetControl(child.InstanceId).WorldBounds.X;
        first.X += 5;
        Check(Math.Abs(world.Models.GetControl(child.InstanceId).WorldBounds.X - x - 5 * world.Models.GetControl(first.ParentInstanceId).Transform.Value.M11) < .01, "House furniture follows normal parent movement", results);
        var repeat = CommunityBuildingGenerator.Generate(CommunitySceneSnapshots.Capture(view), request, library.Buildings, furniture, lots);
        Check(repeat.Buildings == 0 && repeat.Skipped.Count == 2, "Repeated lot population preserves existing houses and contents", results);
        int count = world.Models.Items.Count;
        Check(!view.Controller.Buildings.FurnishHouses() && world.Models.Items.Count == count, "Repeated house furnishing adds no duplicate contents", results);
        string saved = view.Controller.Files.Capture();
        view.Controller.Files.Restore(saved);
        Check(world.Models.Items.Count == count && world.Models.Items.Any(m => m.InstanceId == child.InstanceId && m.ParentInstanceId == first.InstanceId), "Buildings and furniture identities/attachments survive save/reopen", results);
        var free = CommunityBuildingGenerator.Generate(CommunitySceneSnapshots.Capture(view), new CommunityBuildingRequest(CommunityBuildingLibrary.RandomType, null, false), library.Buildings, Array.Empty<CommunityFurnitureAsset>(), Array.Empty<Guid>(), new Point3D(3000, 3000, 0));
        Check(free.Buildings == 1 && free.Models[0].ParentInstanceId == Guid.Empty, "Totally random building selection supports direct surface placement", results);
        world.Models.Select(world.Models.Items.Single(m => m.InstanceId == first.InstanceId));
        view.Controller.Editing.Delete();
        Check(!world.Models.Items.Any(m => m.InstanceId == child.InstanceId), "Deleting a house removes its owned furniture", results);
        var remaining = world.Models.Items.First(m => BuildingDocument.IsBuilding(m.ModelPath));
        var ownedFurniture = world.Models.Items.Where(m => m.ParentInstanceId == remaining.InstanceId).Select(m => m.InstanceId).ToArray();
        world.Models.Select(world.Models.Items.Single(m => m.InstanceId == remaining.ParentInstanceId));
        view.Controller.Editing.Delete();
        Check(!world.Models.Items.Any(m => m.InstanceId == remaining.InstanceId || ownedFurniture.Contains(m.InstanceId)), "Deleting a populated lot removes its house and nested furniture", results);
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
