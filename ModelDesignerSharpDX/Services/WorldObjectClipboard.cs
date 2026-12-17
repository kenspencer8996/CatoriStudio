using System.Text.Json;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Services;
public static class WorldObjectClipboard
{
    public const string Format = "Catori.Studio.3DObjects.v1";
    public static string Copy(ModelWorldSharpDXUC world, IEnumerable<Guid> selected)
    {
        var ids = selected.ToHashSet();
        bool expanded;
        do
        {
            expanded = false;
            foreach (var child in world.Models.Items.Where(model => ids.Contains(model.ParentInstanceId)))
            {
                expanded |= ids.Add(child.InstanceId);
            }
        } while (expanded);
        var data = new WorldObjectClipboardData
        {
            PartProgram = world.Parts.Capture(),
            Models = world.Models.Items.Where(m => ids.Contains(m.InstanceId)).ToList(),
            Paths = world.Paths.Items.Where(p => ids.Contains(p.TargetInstanceId) || p.OwnerInstanceId is Guid pathOwner && ids.Contains(pathOwner) || p.StreetInstanceId is Guid owner && ids.Contains(owner)).ToList()
        };
        bool grew;
        do
        {
            var needed = data.Paths.SelectMany(WorldRouteProgram.References).ToHashSet();
            var additions = world.Paths.Items.Where(p => needed.Contains(p.PathId) && data.Paths.All(old => old.PathId != p.PathId)).ToArray();
            data.Paths.AddRange(additions);
            grew = additions.Length > 0;
        } while (grew);
        data = JsonSerializer.Deserialize(JsonSerializer.Serialize(data, ModelJsonContext.Default.WorldObjectClipboardData), ModelJsonContext.Default.WorldObjectClipboardData)!;
        foreach (var model in data.Models.Where(model => model.ParentInstanceId != Guid.Empty && !ids.Contains(model.ParentInstanceId)))
        {
            model.ParentInstanceId = Guid.Empty;
            model.AttachmentTransform = WorldAttachment.Write(world.Models.GetControl(model.InstanceId).AttachmentFrame);
        }
        return JsonSerializer.Serialize(data, ModelJsonContext.Default.WorldObjectClipboardData);
    }
    public static List<WorldModelInstance> Paste(ModelWorldSharpDXUC world, string json)
    {
        var data = JsonSerializer.Deserialize(json, ModelJsonContext.Default.WorldObjectClipboardData) ?? throw new ArgumentException("The object clipboard is empty.");
        if (data.Version != 1 || data.Models is null || data.Paths is null || data.Models.Any(m => m is null || m.InstanceId == Guid.Empty) || data.Models.Select(m => m.InstanceId).Distinct().Count() != data.Models.Count)
        {
            throw new ArgumentException("The clipboard contains invalid object identities.");
        }
        WorldPathSerialization.Validate(data.Paths);
        WorldAttachment.Validate(data.Models);
        var ids = data.Models.ToDictionary(m => m.InstanceId, _ => Guid.NewGuid());
        var partProgram = ModelDesignerSharpDX.Parts.Part3DClipboard.Prepare(world.Parts.Capture(), data, ids);
        var pathIds = data.Paths.ToDictionary(path => path.PathId, _ => Guid.NewGuid());
        ModelDesignerSharpDX.InternalPaths.ControlInternalPathClipboard.Remap(data.Paths, ids, pathIds);
        var definitionIds = new Dictionary<Guid, Dictionary<Guid, Guid>>();
        foreach (var model in data.Models)
        {
            Guid oldId = model.InstanceId;
            if (BuildingDocument.IsBuilding(model.ModelPath))
            {
                model.ModelPath = BuildingDocument.Encode(BuildingDocument.Clone(BuildingDocument.Read(model.ModelPath), true));
            }
            else if (StreetDocument.IsStreet(model.ModelPath))
            {
                var before = StreetDocument.Read(model.ModelPath);
                var after = StreetDocument.Clone(before, true);
                definitionIds[oldId] = before.Streets.Select((s, i) => (s.Id, NewId: after.Streets[i].Id)).Concat(before.Connections.Select((c, i) => (c.Id, NewId: after.Connections[i].Id))).ToDictionary(pair => pair.Id, pair => pair.NewId);
                model.ModelPath = StreetDocument.Encode(after);
            }
            var frame = WorldAttachment.Read(model.AttachmentTransform);
            var shifted = System.Windows.Media.Media3D.Matrix3D.Identity;
            shifted.Translate(new System.Windows.Media.Media3D.Vector3D(-2, -2, 0));
            shifted.Append(frame);
            if (model.ParentInstanceId == Guid.Empty)
            {
                shifted.Translate(new System.Windows.Media.Media3D.Vector3D(2, 2, 0));
            }
            model.AttachmentTransform = WorldAttachment.Write(shifted);
            model.ParentInstanceId = ids.GetValueOrDefault(model.ParentInstanceId);
            model.InstanceId = ids[oldId];
            model.AttachmentPoints = AttachmentPointDocument.Copy(model.AttachmentPoints, true);
            model.Name += " copy";
            model.X += 2;
            model.Y += 2;
            // Validate every asset before committing any clipboard objects to the active scene.
            using var check = new ModelInstanceControl(model);
        }
        foreach (var path in data.Paths)
        {
            bool untouched = StreetPathGeneration.Fingerprint(path) == path.StreetGeneratedFingerprint;
            path.OwnerInstanceId = path.OwnerInstanceId is Guid pathOwner ? ids.GetValueOrDefault(pathOwner) : null;
            foreach (var frame in path.Keyframes.ToArray())
            {
                if (frame.AutomaticOwnerInstanceId is Guid automaticOwner && !ids.ContainsKey(automaticOwner))
                {
                    path.Keyframes.Remove(frame);
                    continue;
                }
                frame.TargetInstanceId = ids.GetValueOrDefault(frame.TargetInstanceId);
                frame.AutomaticOwnerInstanceId = frame.AutomaticOwnerInstanceId is Guid ownerId ? ids.GetValueOrDefault(ownerId) : null;
            }
            path.PathId = pathIds[path.PathId];
            path.Name += " copy";
            path.TargetInstanceId = ids.GetValueOrDefault(path.TargetInstanceId);
            path.ActionTargetInstanceId = ids.GetValueOrDefault(path.ActionTargetInstanceId);
            if (path.StreetInstanceId is Guid owner)
            {
                path.StreetInstanceId = ids.TryGetValue(owner, out var newOwner) ? newOwner : null;
                int colon = path.StreetPathKey.IndexOf(':');
                if (colon > 0 && Guid.TryParse(path.StreetPathKey[..colon], out var oldDefinition) && definitionIds.TryGetValue(owner, out var mapping) && mapping.TryGetValue(oldDefinition, out var newDefinition))
                {
                    path.StreetPathKey = newDefinition + path.StreetPathKey[colon..];
                }
            }
            foreach (var point in path.Points)
            {
                point.X += 2;
                point.Y += 2;
            }
            if (untouched)
            {
                path.StreetGeneratedFingerprint = StreetPathGeneration.Fingerprint(path);
            }
        }
        world.Playback.Stop();
        var added = new List<Guid>();
        try
        {
            foreach (var model in data.Models)
            {
                world.Models.Add(model, true, false);
                added.Add(model.InstanceId);
            }
            foreach (var path in data.Paths)
            {
                world.Paths.Items.Add(path);
            }
        }
        catch
        {
            foreach (var id in added)
            {
                world.Models.Remove(id);
            }
            foreach (var path in data.Paths)
            {
                world.Paths.Items.Remove(path);
            }
            throw;
        }
        world.Parts.Load(partProgram);
        return data.Models;
    }
    public static int Delete(ModelWorldSharpDXUC world, IEnumerable<Guid> selected)
    {
        var ids = selected.ToHashSet();
        world.Playback.Stop();
        foreach (var model in world.Models.Items.Where(m => ids.Contains(m.InstanceId)).ToArray())
        {
            world.Models.Remove(model.InstanceId);
        }
        foreach (var path in world.Paths.Items.Where(p => ids.Contains(p.TargetInstanceId)))
        {
            path.TargetInstanceId = Guid.Empty;
        }
        return ids.Count;
    }
}

