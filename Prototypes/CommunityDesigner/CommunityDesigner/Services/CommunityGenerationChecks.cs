using System.IO;
using HelixToolkit.Wpf.SharpDX;
using System.Windows;
using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using CommunityDesigner.Views;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityGenerationChecks
{
    public static void Run(CommunityDesignerWindow owner, List<string> results)
    {
        var plan = CommunityLayoutGenerator.Generate(new CommunityGenerationOptions());
        Check(plan.Streets.Count(s => s.IsJunction) == 4 && plan.Streets.Count(s => !s.IsJunction) == 12 && plan.Lots.Count(lot => IndustrialLotDocument.Read(lot.ModelPath).LotType == LotType.Industrial) == 1 && plan.Lots.Any(lot => IndustrialLotDocument.Read(lot.ModelPath).LotType == LotType.Residential), "Default community creates two roads in each direction, four intersections and one industrial lot plus residential frontage", results);
        Check(plan.Streets.Where(s => !s.IsJunction).Select(s => s.Definition.Streets.Single().Name).Distinct().Count() == 4, "Requested roads retain logical names across editable segments", results);
        Check(plan.Models.Select(m => m.InstanceId).Distinct().Count() == plan.Models.Count() && plan.Streets.All(s => StreetDocument.IsStreet(s.Instance.ModelPath)), "Generated roads are independent ordinary native street instances", results);
        Check(plan.Connections.Count == 16, "Every intersection mouth connects to an adjacent road segment", results);
        Check(Continuous(plan), "Vehicle lanes meet across all generated component boundaries", results);
        Check(Clear(plan), "Generated streets and street lots do not overlap", results);
        Check(plan.Lots.All(l => plan.Streets.Any(s => s.Instance.InstanceId == IndustrialLotDocument.Read(l.ModelPath).FrontageStreetInstanceId)), "Every lot references a real frontage street", results);
        foreach (var options in new[] { new CommunityGenerationOptions("Single cross", 1, 0, 8), new CommunityGenerationOptions("Single edge", 0, 1, 8), new CommunityGenerationOptions("Mixed", 3, 2, 12), new CommunityGenerationOptions("Empty", 0, 0, 0), new CommunityGenerationOptions("Dense", 8, 8, 100) })
        {
            var varied = CommunityLayoutGenerator.Generate(options);
            Check(varied.Streets.Count(s => s.IsJunction) == options.CrossStreetCount * options.EdgeStreetCount && varied.Lots.Count(lot => IndustrialLotDocument.Read(lot.ModelPath).LotType == LotType.Industrial) == options.IndustrialLotCount && Clear(varied), "Counts and collision checks: " + options.Name, results);
        }
        foreach (var options in new[] { new CommunityGenerationOptions("", 2, 2, 1), new CommunityGenerationOptions("Invalid", -1, 2, 1), new CommunityGenerationOptions("Invalid", 2, 9, 1), new CommunityGenerationOptions("Invalid", 0, 0, 1), new CommunityGenerationOptions("Invalid", 2, 2, 101) })
        {
            bool rejected = false;
            try
            {
                CommunityLayoutGenerator.Generate(options);
            }
            catch (ArgumentException)
            {
                rejected = true;
            }
            Check(rejected, "Rejects invalid generation parameters " + options, results);
        }
        PreviewAndAccept(owner, results);
    }
    private static void PreviewAndAccept(CommunityDesignerWindow owner, List<string> results)
    {
        string before = owner.Controller.Files.Capture();
        string beforePath = owner.Controller.Files.FilePath;
        var dialog = new CreateCommunityDialog(owner);
        try
        {
            dialog.Show();
            dialog.UpdateLayout();
            Check(dialog.Controller.Preview is not null && owner.Controller.Files.Capture() == before, "Opening initial preview leaves the existing design untouched; preview: " + (dialog.Controller.Preview is null ? "missing" : "ready") + "; status: " + dialog.GenerationStatus.Text, results);
            Check(dialog.CommunityPreview.Models.Items.Count == dialog.Controller.Preview!.Models.Count() && dialog.CommunityPreview.Models.Items.All(m => !dialog.CommunityPreview.Models.GetControl(m.InstanceId).WorldBounds.IsEmpty), "Preview renders all native roads, intersections and both lot types", results);
            Check(Fits(dialog.CommunityPreview), "Preview camera includes every component within the view", results);
            dialog.CrossStreetCountInput.Text = "1";
            dialog.EdgeStreetCountInput.Text = "1";
            dialog.IndustrialLotCountInput.Text = "3";
            Check(dialog.Controller.Apply() && dialog.CommunityPreview.Models.Items.Count == dialog.Controller.Preview!.Models.Count(), "Repeated Apply replaces the previous preview without duplicates", results);
            Check(owner.Controller.Files.Capture() == before && owner.Controller.Files.FilePath == beforePath, "Apply preserves source geometry, camera, paths, metadata and file path", results);
            string preview = dialog.Controller.PreviewDocument;
            dialog.CrossStreetCountInput.Text = "not a count";
            Check(!dialog.Controller.Apply() && dialog.Controller.PreviewDocument == preview && owner.Controller.Files.Capture() == before, "Invalid input keeps the last valid preview and original design", results);
            dialog.Controller.Cancel();
            Check(owner.Controller.Files.Capture() == before && owner.Controller.Files.FilePath == beforePath, "Cancel discards repeated previews without altering the open design", results);
        }
        finally
        {
            dialog.Controller.Dispose();
        }
        var accepted = new CreateCommunityDialog(owner);
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".community.json");
        try
        {
            accepted.CommunityNameInput.Text = "Acceptance community";
            accepted.CrossStreetCountInput.Text = "1";
            accepted.EdgeStreetCountInput.Text = "1";
            accepted.IndustrialLotCountInput.Text = "2";
            Check(!accepted.Controller.Accept("invalid\0path") && owner.Controller.Files.Capture() == before, "A failed save leaves the original design intact", results);
            accepted.IndustrialLotCountInput.Text = "3";
            Check(accepted.Controller.Accept(path), "Accept regenerates changed parameters and saves the community", results);
            Check(File.Exists(path) && owner.Controller.Files.FilePath == path && owner.Controller.Files.CommunityName == "Acceptance community" && owner.CommunitySurface.Models.Items.Count == accepted.Controller.Preview!.Models.Count(), "Accepted community replaces the design with the saved name, counts and file path", results);
            Check(owner.Controller.Camera.HasVisibleComponent() && Fits(owner.CommunitySurface), "Accepted community is fitted into the camera", results);
            string saved = File.ReadAllText(path);
            var ids = owner.CommunitySurface.Models.Items.Select(m => m.InstanceId).Order().ToArray();
            int paths = owner.CommunitySurface.Paths.Items.Count;
            owner.Controller.Files.Restore(CommunityDocument.Import(path));
            Check(ids.SequenceEqual(owner.CommunitySurface.Models.Items.Select(m => m.InstanceId).Order()) && paths == owner.CommunitySurface.Paths.Items.Count && owner.Controller.Connections.Connections.Count == 4, "Save and reopen preserve component identities, connections and vehicle paths", results);
            EditAccepted(owner, results);
            owner.Controller.Files.Restore(saved);
            Check(owner.Controller.Files.CommunityName == "Acceptance community", "Community name survives later saves and reopen", results);
        }
        finally
        {
            accepted.Controller.Dispose();
            accepted.Close();
            File.Delete(path);
        }
    }
    private static void EditAccepted(CommunityDesignerWindow owner, List<string> results)
    {
        var world = owner.CommunitySurface;
        var road = world.Models.Items.First(m => StreetDocument.IsStreet(m.ModelPath) && StreetDocument.Read(m.ModelPath).Streets.Count == 1);
        world.Models.Select(road);
        var definition = (StreetDefinition)owner.ComponentArmList.SelectedItem;
        definition.ShoulderWidth = 3;
        Check(owner.Controller.Editing.Apply() && StreetDocument.Read(road.ModelPath).Streets.Single().ShoulderWidth == 3, "Generated streets use the existing street property editor", results);
        road.X += 25;
        road.RotationZ = 15;
        Check(world.Models.GetControl(road.InstanceId).WorldBounds.SizeX > 0, "Generated streets move and rotate using standard model controls", results);
        var lots = world.Models.Items.Where(m => IndustrialLotDocument.IsLot(m.ModelPath)).ToArray();
        string otherLot = lots[1].ModelPath;
        world.Models.Select(lots[0]);
        ((IndustrialLotDefinition)owner.LotPropertiesPanel.DataContext).Depth = 125;
        Check(owner.Controller.LotEditing.Apply() && IndustrialLotDocument.Read(lots[0].ModelPath).Depth == 125 && lots[1].ModelPath == otherLot, "Individual lot dimensions can be edited without changing another lot", results);
        lots[0].X += 40;
        lots[0].RotationZ += 25;
        Check(world.Models.GetControl(lots[0].InstanceId).WorldBounds.SizeY > 0, "Individual lots move and rotate through standard model controls", results);
        world.Models.Select(road);
        owner.Controller.Editing.Delete();
        Check(!world.Models.Items.Any(m => m.InstanceId == road.InstanceId) && !world.Paths.Items.Any(p => p.StreetInstanceId == road.InstanceId), "Deleting a generated road removes its owned routes", results);
        var manual = owner.Controller.Place("T-intersection", new Point3D(2000, 2000, 0));
        Check(world.Models.Items.Contains(manual), "Accepted layouts can be extended manually with ordinary intersections", results);
        world.Models.Select(lots[0]);
        owner.Controller.Editing.Delete();
        Check(!world.Models.Items.Contains(lots[0]), "Individual industrial lots can be selected and deleted", results);
    }
    private static bool Fits(ModelDesignerSharpDX.Views.ModelWorldSharpDXUC world)
    {
        var viewport = world.Designer.Viewport;
        if (viewport.Camera is not HelixToolkit.Wpf.SharpDX.ProjectionCamera camera || viewport.ActualWidth <= 0 || viewport.ActualHeight <= 0)
        {
            return false;
        }
        var matrix = camera.GetViewProjectionMatrix3D(viewport.ActualWidth / viewport.ActualHeight);
        var forward = camera.LookDirection;
        forward.Normalize();
        foreach (var model in world.Models.Items)
        {
            var b = world.Models.GetControl(model.InstanceId).WorldBounds;
            foreach (double x in new[] { b.X, b.X + b.SizeX })
            {
                foreach (double y in new[] { b.Y, b.Y + b.SizeY })
                {
                    foreach (double z in new[] { b.Z, b.Z + b.SizeZ })
                    {
                        var point = new Point3D(x, y, z);
                        var projected = matrix.Transform(point);
                        double distance = Vector3D.DotProduct(point - camera.Position, forward);
                        if (Math.Abs(projected.X) > 1 || Math.Abs(projected.Y) > 1 || distance < camera.NearPlaneDistance || distance > camera.FarPlaneDistance)
                        {
                            return false;
                        }
                    }
                }
            }
        }
        return true;
    }
    private static bool Continuous(CommunityGenerationPlan plan)
    {
        foreach (var link in plan.Connections)
        {
            var component = plan.Streets.Single(s => s.Instance.InstanceId == link.FromInstanceId);
            var mouth = CommunityEndpointGeometry.Read(component.Definition, component.Instance.InstanceId, new TranslateTransform3D(component.Instance.X, component.Instance.Y, 0)).Single(e => e.StreetId == link.FromStreetId && e.End == link.FromEnd).Position;
            var from = plan.Paths.Where(p => p.StreetInstanceId == link.FromInstanceId && p.Color == "DeepSkyBlue").SelectMany(p => new[] { p.Points[0].Position, p.Points[^1].Position }).Where(p => (p - mouth).Length < 20).ToArray();
            var to = plan.Paths.Where(p => p.StreetInstanceId == link.ToInstanceId && p.Color == "DeepSkyBlue").SelectMany(p => new[] { p.Points[0].Position, p.Points[^1].Position }).ToArray();
            if (from.Length < 2 || from.Any(p => !to.Any(q => (p - q).Length < .001)))
            {
                return false;
            }
        }
        return true;
    }
    private static bool Clear(CommunityGenerationPlan plan)
    {
        var bounds = plan.Streets.Select(s => s.Footprint).ToList();
        foreach (var lot in plan.Lots)
        {
            var definition = IndustrialLotDocument.Read(lot.ModelPath);
            bool horizontal = lot.RotationZ == 0;
            double width = horizontal ? definition.Width : definition.Depth;
            double depth = horizontal ? definition.Depth : definition.Width;
            bounds.Add(new Rect(lot.X - width / 2, lot.Y - depth / 2, width, depth));
        }
        for (int i = 0; i < bounds.Count; i++)
        {
            if (bounds.Skip(i + 1).Any(b => CommunityLotGenerator.Overlaps(bounds[i], b)))
            {
                return false;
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
    }
}
