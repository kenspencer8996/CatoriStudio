using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Views;
namespace CommunityDesigner.Services;
public static class CommunityDesignerChecks
{
    public static int Run()
    {
        var results = new List<string>();
        CommunityDesignerWindow? view = null;
        try
        {
            foreach (var item in CommunityToolboxCatalog.Items)
            {
                Check(Application.GetResourceStream(new Uri(item.IconSource, UriKind.Relative)) is not null, "PNG resource: " + item.Label, results);
                var block = StreetPresets.Create(item.Preset);
                StreetValidation.Validate(block);
                Check(block.Streets.Count > 0, "Supported preset: " + item.Preset, results);
            }
            view = new CommunityDesignerWindow();
            view.Controller.ResetPlacementCamera();
            var camera = (HelixToolkit.Wpf.SharpDX.ProjectionCamera)view.CommunitySurface.Designer.Viewport.Camera!;
            Check(camera.LookDirection.Z < -1000 && camera.UpDirection.Y == 1 && camera.FarPlaneDistance > camera.Position.Z, "Starting camera looks down on the street plane within clipping range", results);
            Check(view.Controller.Input.CanTransform, "Native component transforms take priority with Paths panel closed", results);
            view.CommunitySurface.TogglePathsPanel();
            Check(!view.Controller.Input.CanTransform, "Explicit Paths panel keeps native path/keyframe editing available", results);
            view.CommunitySurface.TogglePathsPanel();
            var first = view.Controller.Place("Straight street", new Point3D(10, 20, 0));
            var second = view.Controller.Place("Straight street", new Point3D(400, 20, 0));
            Check(first.InstanceId != second.InstanceId, "Repeated placements have independent instance IDs", results);
            var a = StreetDocument.Read(first.ModelPath);
            var b = StreetDocument.Read(second.ModelPath);
            Check(a.Id != b.Id && a.Streets[0].Id != b.Streets[0].Id, "Repeated placements have independent definition IDs", results);
            Check(view.CommunitySurface.Models.Selected == second, "Placed component is selected", results);
            var paths = view.CommunitySurface.Paths.Items.Where(p => p.StreetInstanceId == first.InstanceId).ToArray();
            Check(paths.Any(p => p.Name.Contains("lane", StringComparison.OrdinalIgnoreCase)), "Vehicle routes generated", results);
            Check(paths.Any(p => p.Name.Contains("sidewalk", StringComparison.OrdinalIgnoreCase)), "Pedestrian routes generated", results);
            var before = paths[0].Points[0].Position;
            var sidewalk = paths.First(p => p.Name.Contains("sidewalk", StringComparison.OrdinalIgnoreCase));
            var sidewalkBefore = sidewalk.Points[0].Position;
            first.X += 25;
            Check(Math.Abs(paths[0].Points[0].X - before.X - 25) < 0.001, "Existing transform synchronizes owned paths", results);
            Check(Math.Abs(sidewalk.Points[0].X - sidewalkBefore.X - 25) < 0.001, "Pedestrian path follows component movement", results);
            Check(second.X == 400, "Moving one component leaves another unchanged", results);
            var laneBeforeRotation = paths[0].Points[0].Position;
            var walkBeforeRotation = sidewalk.Points[0].Position;
            first.RotationZ = 90;
            var laneAfterRotation = paths[0].Points[0].Position;
            var walkAfterRotation = sidewalk.Points[0].Position;
            Check(Math.Abs(laneAfterRotation.X - (first.X - laneBeforeRotation.Y + first.Y)) < 0.001 && Math.Abs(laneAfterRotation.Y - (first.Y + laneBeforeRotation.X - first.X)) < 0.001, "Vehicle path rotates with component", results);
            Check(Math.Abs(walkAfterRotation.X - (first.X - walkBeforeRotation.Y + first.Y)) < 0.001 && Math.Abs(walkAfterRotation.Y - (first.Y + walkBeforeRotation.X - first.X)) < 0.001, "Pedestrian path rotates with component", results);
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
            var owned = view.CommunitySurface.Paths.Items.Where(p => p.StreetInstanceId == copy.InstanceId).Select(p => p.PathId).ToHashSet();
            view.CommunitySurface.Paths.Items.First(p => owned.Contains(p.PathId)).Points[0].X += 1;
            var unrelated = view.CommunitySurface.Paths.Items.Where(p => p.StreetInstanceId == second.InstanceId).Select(p => p.PathId).ToHashSet();
            view.Controller.Editing.Delete();
            Check(!view.CommunitySurface.Models.Items.Contains(copy), "Delete removes selected component", results);
            Check(!view.CommunitySurface.Paths.Items.Any(p => owned.Contains(p.PathId)), "Delete removes all owned routes including edited paths", results);
            Check(unrelated.All(id => view.CommunitySurface.Paths.Items.Any(p => p.PathId == id)), "Delete preserves unrelated component paths", results);
            var junction = view.Controller.Place("Intersection", new Point3D(4000, 2000, 0));
            var approach = view.Controller.Place("Straight street", new Point3D(5500, 2000, 0));
            var target = CommunityEndpointGeometry.Read(view.CommunitySurface, junction).OrderByDescending(p => p.Position.X).First();
            var source = CommunityEndpointGeometry.Read(view.CommunitySurface, approach).First();
            var offset = target.Position - source.Position + target.Outward * 20;
            approach.X += offset.X;
            approach.Y += offset.Y;
            Check(view.Controller.Connections.Candidate(approach.InstanceId) is not null, "Nearby compatible endpoints produce a snap candidate", results);
            var keyedPath = view.CommunitySurface.Paths.Items.First(p => p.StreetInstanceId == approach.InstanceId);
            keyedPath.Keyframes.Add(new ModelDesignerSharpDX.Models.WorldPathKeyframe { PositionPercent = 50, Duration = 1 });
            var pathIdentity = keyedPath.PathId;
            Check(view.Controller.Connections.Snap(approach.InstanceId), "Straight street snaps to intersection", results);
            var link = view.Controller.Connections.Connections.Single();
            var matched = CommunityEndpointGeometry.Read(view.CommunitySurface, approach).Single(p => p.StreetId == link.FromStreetId && p.End == link.FromEnd);
            Check((matched.Position - target.Position).Length < 0.001, "Snapping aligns endpoints in world coordinates", results);
            Check(System.Windows.Media.Media3D.Vector3D.DotProduct(matched.Outward, target.Outward) < -0.999, "Snapping aligns endpoint orientations", results);
            Check(keyedPath.PathId == pathIdentity && keyedPath.Keyframes.Count == 1, "Snapping preserves associated path IDs and keyframes", results);
            view.Controller.Connections.Disconnect(approach.InstanceId);
            Check(view.Controller.Connections.Connections.Count == 0, "Explicit disconnect removes connection references", results);
            view.Controller.Connections.Enabled = false;
            Check(!view.Controller.Connections.Snap(approach.InstanceId), "Disabled snapping leaves geometry untouched", results);
            view.Controller.Connections.Enabled = true;
            Check(view.Controller.Connections.Snap(approach.InstanceId), "Disconnected compatible endpoint can reconnect", results);
            view.CommunitySurface.Models.Select(approach);
            view.Controller.Editing.Delete();
            Check(view.Controller.Connections.Connections.Count == 0, "Deleting a connected component removes references", results);
            var curve = view.Controller.Place("Curved street", new Point3D(7000, 2000, 0));
            var curveDefinition = StreetDocument.Read(curve.ModelPath);
            Check(curveDefinition.Streets[0].Centerline.Points.All(p => p.Z == 0), "Toolbox curve stays level", results);
            var curveSample = StreetLayout.Sample(curveDefinition.Streets[0]);
            Check(StreetLayout.Tangent(curveSample, curveSample.Points.Count / 2).Y > StreetLayout.Tangent(curveSample, 0).Y, "Toolbox curve has the S bend shown by its icon", results);
            var curveBounds = StreetLayout.Information(curveDefinition).Boundaries.Values.SelectMany(p => p).ToArray();
            Check(Math.Abs(curveBounds.Min(p => p.X) + curveBounds.Max(p => p.X)) < .001 && Math.Abs(curveBounds.Min(p => p.Y) + curveBounds.Max(p => p.Y)) < .001, "Visible curve is centered on its placement anchor", results);
            var freeTarget = CommunityEndpointGeometry.Read(view.CommunitySurface, junction).OrderByDescending(p => p.Position.Y).First();
            var curveStart = CommunityEndpointGeometry.Read(view.CommunitySurface, curve).First();
            var curveOffset = freeTarget.Position - curveStart.Position + freeTarget.Outward * 15;
            curve.X += curveOffset.X;
            curve.Y += curveOffset.Y;
            curve.RotationZ += 25;
            // Rotation uses the existing native origin pivot; position the start near its target again.
            curveStart = CommunityEndpointGeometry.Read(view.CommunitySurface, curve).First();
            curveOffset = freeTarget.Position - curveStart.Position + freeTarget.Outward * 15;
            curve.X += curveOffset.X;
            curve.Y += curveOffset.Y;
            Check(view.Controller.Connections.Snap(curve.InstanceId), "Rotated curved street connects to intersection", results);
            var curvePath = view.CommunitySurface.Paths.Items.First(p => p.StreetInstanceId == curve.InstanceId);
            curvePath.Keyframes.Add(new ModelDesignerSharpDX.Models.WorldPathKeyframe { PositionPercent = 40, Duration = 2 });
            view.CommunitySurface.Models.Select(curve);
            var accessory = view.Controller.Editing.AddAccessory(ModelDesignerSharpDX.Controls.SceneComponentControl.SimpleCarAssetReference);
            var accessoryBefore = view.CommunitySurface.Models.GetControl(accessory.InstanceId).WorldBounds;
            var curvePathBefore = curvePath.Points[0].Position;
            curve.X += 50;
            Check(Math.Abs(view.CommunitySurface.Models.GetControl(accessory.InstanceId).WorldBounds.X - accessoryBefore.X - 50) < 0.001, "Associated accessory follows parent movement", results);
            Check(Math.Abs(curvePath.Points[0].X - curvePathBefore.X - 50) < 0.001 && curvePath.Keyframes.Count == 1, "Keyframed route follows parent movement", results);
            curve.X -= 50;
            Check(view.Controller.Connections.Snap(curve.InstanceId), "Moved component reconnects without affecting other streets", results);
            string saved = view.Controller.Files.Capture();
            int modelCount = view.CommunitySurface.Models.Items.Count;
            int routeCount = view.CommunitySurface.Paths.Items.Count;
            int connectionCount = view.Controller.Connections.Connections.Count;
            view.Controller.Files.Restore(saved);
            Check(view.CommunitySurface.Models.Items.Count == modelCount && view.CommunitySurface.Paths.Items.Count == routeCount, "Save/reopen restores all instances and associated paths", results);
            Check(view.Controller.Connections.Connections.Count == connectionCount && connectionCount > 0, "Save/reopen restores network connections", results);
            Check(view.CommunitySurface.Paths.Items.Single(p => p.PathId == curvePath.PathId).Keyframes.Count == 1, "Save/reopen restores path IDs and keyframes", results);
            var reloadedPath = view.CommunitySurface.Paths.Items.Single(p => p.PathId == curvePath.PathId);
            var firstReloadedPoint = reloadedPath.Points[0].Position;
            var reloadedModel = view.CommunitySurface.Models.Items.Single(m => m.InstanceId == curve.InstanceId);
            reloadedModel.X += 5;
            Check(Math.Abs(reloadedPath.Points[0].X - firstReloadedPoint.X - 5) < 0.001, "First move after reopen carries keyframed routes with component", results);
            reloadedModel.X -= 5;
            Check(view.Controller.Connections.Snap(reloadedModel.InstanceId), "Reopened component can reconnect after moving", results);
            Check(view.CommunitySurface.Models.Items.Single(m => m.InstanceId == accessory.InstanceId).ParentInstanceId == curve.InstanceId, "Save/reopen restores accessory ownership", results);
            var corrupt = System.Text.Json.Nodes.JsonNode.Parse(saved)!.AsObject();
            corrupt[CommunityDocument.MetadataKey]!["Connections"]![0]!["FromInstanceId"] = Guid.NewGuid().ToString();
            bool rejected = false;
            try
            {
                view.Controller.Files.Restore(corrupt.ToJsonString());
            }
            catch (System.IO.InvalidDataException)
            {
                rejected = true;
            }
            Check(rejected && view.CommunitySurface.Models.Items.Count == modelCount, "Invalid connection references rejected without replacing arrangement", results);
            var restoredCurve = view.CommunitySurface.Models.Items.Single(m => m.InstanceId == curve.InstanceId);
            view.CommunitySurface.Models.Select(restoredCurve);
            var duplicateWithAccessory = view.Controller.Editing.Duplicate()!;
            Check(view.CommunitySurface.Models.Items.Any(m => m.ParentInstanceId == duplicateWithAccessory.InstanceId), "Duplicate includes independently owned accessories", results);
            view.Controller.Editing.Delete();
            Check(!view.CommunitySurface.Models.Items.Any(m => m.ParentInstanceId == duplicateWithAccessory.InstanceId), "Deleting duplicate removes its accessories", results);
            view.CommunitySurface.Models.Select(restoredCurve);
            view.Controller.Editing.Delete();
            Check(!view.CommunitySurface.Models.Items.Any(m => m.InstanceId == accessory.InstanceId), "Deleting street removes owned accessory", results);
            Check(view.Controller.Connections.Connections.Count == 0, "Deleting street removes its saved connection", results);
            string legacyFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".streetblock.json");
            try
            {
                StreetDocument.Save(legacyFile, StreetPresets.Create("T-intersection"));
                string legacy = CommunityDocument.Import(legacyFile);
                view.Controller.Files.Restore(legacy);
                Check(view.CommunitySurface.Models.Items.Count == 1 && StreetDocument.Read(view.CommunitySurface.Models.Items[0].ModelPath).Streets.Count == 3, "Existing street block definitions import as an independent component", results);
                Check(view.CommunitySurface.Paths.Items.Count > 0, "Legacy definition import generates ordinary Studio paths", results);
            }
            finally
            {
                File.Delete(legacyFile);
            }
            var chainA = view.Controller.Place("Straight street", new Point3D(10000, 0, 0));
            var chainB = view.Controller.Place("Straight street", new Point3D(10320, 0, 0));
            Check(chainB.X == 10320 && chainB.Y == 0 && view.Controller.Connections.Connections.Count == 0, "Toolbox placement stays at cursor even near a compatible endpoint", results);
            Check(view.Controller.Connections.Snap(chainB.InstanceId), "Placed streets connect when snapping is explicitly requested", results);
            var oldConnection = view.Controller.Connections.Connections.Single();
            view.Controller.Connections.Enabled = false;
            var chainC = view.Controller.Place("Straight street", new Point3D(15000, 2000, 0));
            chainC.RotationZ = 90;
            var chainEnd = CommunityEndpointGeometry.Read(view.CommunitySurface, chainB).OrderByDescending(p => p.Position.X).First();
            var chainStart = CommunityEndpointGeometry.Read(view.CommunitySurface, chainC).First();
            var chainOffset = chainEnd.Position - chainStart.Position + new Vector3D(20, 0, 0);
            chainC.X += chainOffset.X;
            chainC.Y += chainOffset.Y;
            view.Controller.Connections.Enabled = true;
            Check(view.Controller.Connections.Snap(chainB.InstanceId), "Component with an existing connection can snap its free end", results);
            Check(view.Controller.Connections.Connections.Count == 1 && view.Controller.Connections.Connections.All(c => c.Id != oldConnection.Id), "Realigning a component removes any prior connection that no longer meets", results);
            Check(!view.CommunitySurface.Paths.Items.Any(p => p.StreetInstanceId == oldConnection.Id), "Invalidated connection routes are removed", results);
            view.Show();
            view.UpdateLayout();
            string userCommunity = Path.Combine(AppContext.BaseDirectory, "Acceptance", "User-saved-network.json");
            view.Controller.Files.Restore(File.ReadAllText(userCommunity));
            Check(view.CommunitySurface.Models.Items.Count == 4, "User saved network restores all four components", results);
            Check(view.Controller.Camera.HasVisibleComponent(), "User saved network is framed inside the visible camera range", results);
            Check(view.FontSize == 14, "Community Designer tool fonts are fourteen pixels", results);
            CommunityGenerationChecks.Run(view, results);
            CommunityStreetNetworkChecks.Run(view, results);
            CommunityFinishingChecks.Run(view, results);
            view.Close();
            string legacyCommunityFixture = Path.Combine(AppContext.BaseDirectory, "Acceptance", "User-saved-network.json");
            string legacyJson = File.ReadAllText(legacyCommunityFixture);
            var legacyMetadata = CommunityDocument.Read(legacyJson);
            using var legacyDocument = System.Text.Json.JsonDocument.Parse(legacyJson);
            int expectedConnections = legacyDocument.RootElement.GetProperty("StreetNetworkDesigner").GetProperty("Connections").GetArrayLength();
            Check(legacyMetadata.Connections.Count == expectedConnections, "Legacy network connections remain readable", results);
            string communityJson = CommunityDocument.Write(legacyJson, legacyMetadata.Connections, legacyMetadata.SnappingEnabled);
            using var communityDocument = System.Text.Json.JsonDocument.Parse(communityJson);
            Check(communityDocument.RootElement.TryGetProperty("CommunityDesigner", out _) && !communityDocument.RootElement.TryGetProperty("StreetNetworkDesigner", out _), "New saves use Community Designer metadata", results);
            string communityFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".community.json");
            try
            {
                CommunityDocument.Save(communityFile, communityJson);
                var reopened = CommunityDocument.Read(CommunityDocument.Import(communityFile));
                Check(reopened.Connections.Count == expectedConnections, "Community files save and reopen with connections intact", results);
            }
            finally
            {
                File.Delete(communityFile);
            }
            results.Add("PASS: Initial toolbox and placement checks completed.");
            File.WriteAllLines("community-designer-checks.log", results);
            return 0;
        }
        catch (Exception error)
        {
            results.Add(error.ToString());
            File.WriteAllLines("community-designer-checks.log", results);
            return 1;
        }
        finally
        {
            view?.Controller.Dispose();
            view?.CommunitySurface.Dispose();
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
