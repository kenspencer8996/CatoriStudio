using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Microsoft.Win32;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class WorldStreetController
{
    private readonly ModelWorldSharpDXUC view;
    private ModelWorld? bound;
    private readonly Dictionary<Guid, Matrix3D> transforms = new();
    private bool synchronizing;
    public WorldStreetController(ModelWorldSharpDXUC view)
    {
        this.view = view;
        Bind();
    }
    public void Bind()
    {
        if (bound is not null)
        {
            bound.TransformChanged -= Synchronize;
            bound.Changed -= Track;
            bound.SelectionChanged -= Track;
        }
        transforms.Clear();
        bound = view.Models;
        bound.TransformChanged += Synchronize;
        bound.Changed += Track;
        bound.SelectionChanged += Track;
        Track();
    }
    private void Track()
    {
        foreach (var id in transforms.Keys.Where(id => view.Models.Items.All(m => m.InstanceId != id)).ToArray())
        {
            // A removed block leaves edited paths available as independent paths; untouched generated paths are removed.
            foreach (var path in view.Paths.Items.Where(p => p.StreetInstanceId == id).ToArray())
            {
                if (path.Keyframes.Count == 0 && path.NextPathId is null && path.RouteSet is null && !WorldRouteProgram.TemplateIds(view.Paths.Items).Contains(path.PathId) && StreetPathGeneration.Fingerprint(path) == path.StreetGeneratedFingerprint)
                {
                    view.Paths.Items.Remove(path);
                }
                else
                {
                    path.StreetInstanceId = null;
                }
            }
            transforms.Remove(id);
        }
        foreach (var model in view.Models.Items.Where(m => (StreetDocument.IsStreet(m.ModelPath) || BuildingDocument.IsBuilding(m.ModelPath))))
        {
            transforms.TryAdd(model.InstanceId, view.Models.GetControl(model.InstanceId).Transform.Value);
        }
    }
    private void Synchronize()
    {
        if (synchronizing)
        {
            return;
        }
        synchronizing = true;
        try
        {
            bool siteTransformsChanged = false;
            foreach (var model in view.Models.Items.Where(m => (StreetDocument.IsStreet(m.ModelPath) || BuildingDocument.IsBuilding(m.ModelPath))))
            {
                var current = view.Models.GetControl(model.InstanceId).Transform.Value;
                if (!transforms.TryGetValue(model.InstanceId, out var previous) || current == previous)
                {
                    transforms[model.InstanceId] = current;
                    continue;
                }
                siteTransformsChanged = true;
                if (!previous.HasInverse)
                {
                    continue;
                }
                previous.Invert();
                var delta = Matrix3D.Multiply(previous, current);
                foreach (var path in view.Paths.Items.Where(p => p.StreetInstanceId == model.InstanceId))
                {
                    bool untouched = StreetPathGeneration.Fingerprint(path) == path.StreetGeneratedFingerprint;
                    foreach (var point in path.Points)
                    {
                        var p = delta.Transform(point.Position);
                        point.X = p.X;
                        point.Y = p.Y;
                        point.Z = p.Z;
                    }
                    if (untouched)
                    {
                        path.StreetGeneratedFingerprint = StreetPathGeneration.Fingerprint(path);
                    }
                }
                transforms[model.InstanceId] = current;
            }
            // Street movement can also change the nearest driveway connection.
            foreach(var building in view.Models.Items.Where(m => siteTransformsChanged && BuildingDocument.IsBuilding(m.ModelPath)))
                view.Buildings.RegenerateSite(building);
        }
        finally
        {
            synchronizing = false;
        }
    }
    public WorldModelInstance Add(StreetBlockDefinition block, WorldModelInstance? original = null)
    {
        var instance = new WorldModelInstance
        {
            Name = block.Name,
            ModelPath = StreetDocument.Encode(block),
            SourceYUp = false,
            X = original is null ? 0 : original.X + view.Models.GetControl(original.InstanceId).WorldBounds.SizeX + 30,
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
        Regenerate(instance, false);
        return instance;
    }
    public string Regenerate(WorldModelInstance instance, bool replaceEdited)
    {
        view.Playback.Stop();
        string status = StreetPathGeneration.Regenerate(view.Paths, StreetPathGeneration.Generate(StreetDocument.Read(instance.ModelPath), instance.InstanceId, view.Models.GetControl(instance.InstanceId).Transform), instance.InstanceId, replaceEdited);
        view.WorldStatusText.Text = status;
        return status;
    }
    public void Create()
    {
        Edit(null, false);
    }
    public void AddSaved()
    {
        var picker = new OpenFileDialog { Filter = "Streets and communities|*.street.json;*.streetblock.json;*.community.json;*.streetnetwork.json;*.streetnetworktest.json|JSON documents|*.json" };
        if (picker.ShowDialog(Window.GetWindow(view)) == true)
        {
            Run(() => AddFile(picker.FileName));
        }
    }
    public void AddFile(string path)
    {
        string json = File.ReadAllText(path);
        if (WorldSceneState.IsSceneDocument(json))
        {
            var result = CommunitySceneImport.Import(view, json);
            view.WorldStatusText.Text = $"Imported community: {result.Models} objects and {result.Paths} paths. Save the Studio view to retain it.";
        }
        else Add(StreetDocument.Read(path));
    }
    public void EditSelected(bool copy)
    {
        if (view.Models.Selected is { } selected && StreetDocument.IsStreet(selected.ModelPath))
        {
            Edit(selected, copy);
        }
    }
    private void Edit(WorldModelInstance? original, bool copy)
    {
        Run(() =>
        {
            var block = original is null ? StreetPresets.Create("Straight street") : StreetDocument.Clone(StreetDocument.Read(original.ModelPath), copy);
            Guid oldId = block.Id;
            var dialog = new StreetDesignerWindow { Owner = Window.GetWindow(view) };
            dialog.Controller.Load(block, copy ? "" : block.SourcePath);
            if (dialog.ShowDialog() == true && dialog.Controller.Result is { } result)
            {
                if (original is null || copy || result.Id != oldId)
                {
                    Add(result, original);
                }
                else
                {
                    // Embedded instances are independent; editing one never silently changes other copies.
                    view.Playback.Stop();
                    view.Models.ReplaceAsset(original.InstanceId, StreetDocument.Encode(result));
                    Regenerate(original, false);
                }
            }
        });
    }
    public WorldModelInstance Copy(WorldModelInstance original)
    {
        var before = StreetDocument.Read(original.ModelPath);
        var after = StreetDocument.Clone(before, true);
        var idMap = before.Streets.Select((s, i) => (s.Id, NewId: after.Streets[i].Id)).Concat(before.Connections.Select((c, i) => (c.Id, NewId: after.Connections[i].Id))).ToDictionary(pair => pair.Id, pair => pair.NewId);
        var copy = Add(after, original);
        // Recreate generated routes with independent identities; copy manually edited coordinates and keyframes too.
        var originals = view.Paths.Items.Where(p => p.StreetInstanceId == original.InstanceId).ToArray();
        var generated = view.Paths.Items.Where(p => p.StreetInstanceId == copy.InstanceId).ToArray();
        double dx = copy.X - original.X;
        double dy = copy.Y - original.Y;
        double dz = copy.Z - original.Z;
        foreach (var candidate in generated)
        {
            view.Paths.Items.Remove(candidate);
        }
        foreach (var old in originals)
        {
            var path = WorldPathSerialization.Read(WorldPathSerialization.Write(new[] { old })).Single();
            path.PathId = Guid.NewGuid();
            path.TargetInstanceId = Guid.Empty;
            path.StreetInstanceId = copy.InstanceId;
            path.Name += " copy";
            int separator = path.StreetPathKey.IndexOf(':');
            if (separator > 0 && Guid.TryParse(path.StreetPathKey[..separator], out var sourceId) && idMap.TryGetValue(sourceId, out var newId))
            {
                path.StreetPathKey = newId + path.StreetPathKey[separator..];
            }
            bool untouched = StreetPathGeneration.Fingerprint(old) == old.StreetGeneratedFingerprint;
            foreach (var point in path.Points)
            {
                point.X += dx;
                point.Y += dy;
                point.Z += dz;
            }
            if (untouched)
            {
                path.StreetGeneratedFingerprint = StreetPathGeneration.Fingerprint(path);
            }
            view.Paths.Items.Add(path);
        }
        return copy;
    }
    public void CopySelected()
    {
        Run(() =>
        {
            if (view.Models.Selected is { } selected && StreetDocument.IsStreet(selected.ModelPath))
            {
                Copy(selected);
            }
        });
    }
    public void RegenerateSelected(bool replaceEdited)
    {
        Run(() =>
        {
            if (view.Models.Selected is { } selected && StreetDocument.IsStreet(selected.ModelPath))
            {
                if (!replaceEdited || MessageBox.Show(Window.GetWindow(view), "Replace coordinates of manually edited/keyframed street paths? Path IDs, targets and keyframes are retained.", "Regenerate street paths", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    Regenerate(selected, replaceEdited);
                }
            }
        });
    }
    public void PlaceAccessories()
    {
        if (view.Models.Selected is not { } selected || !StreetDocument.IsStreet(selected.ModelPath))
        {
            return;
        }
        var picker = new OpenFileDialog { Filter = "Accessory model|*.glb;*.obj" };
        if (picker.ShowDialog(Window.GetWindow(view)) == true)
        {
            Run(() =>
            {
                ModelBackground.ValidatePath(picker.FileName);
                var locations = StreetLayout.Information(StreetDocument.Read(selected.ModelPath), view.Models.GetControl(selected.InstanceId).Transform).Accessories;
                foreach (var location in locations)
                {
                    view.Models.Add(new WorldModelInstance { Name = Path.GetFileNameWithoutExtension(picker.FileName), ModelPath = picker.FileName, X = location.X, Y = location.Y, Z = location.Z, RotationZ = location.RotationZ });
                }
            });
        }
    }
    public void UpdateMenu(ContextMenu menu)
    {
        bool street = view.Models.Selected is { } selected && StreetDocument.IsStreet(selected.ModelPath);
        foreach (var item in menu.Items.OfType<MenuItem>().Where(m => m.Tag as string == "Street"))
        {
            item.Visibility = street ? Visibility.Visible : Visibility.Collapsed;
        }
    }
    private void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e) when (e is ArgumentException or IOException or InvalidOperationException or System.Text.Json.JsonException or FormatException)
        {
            view.WorldStatusText.Text = e.Message;
        }
    }
}
