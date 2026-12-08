using HelixToolkit;
using GeometryModel3D = System.Windows.Media.Media3D.GeometryModel3D;
using DiffuseMaterial = System.Windows.Media.Media3D.DiffuseMaterial;
using System.Numerics;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using HelixToolkit.Maths;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using Mesh = HelixToolkit.SharpDX.MeshGeometry3D;
using Material = HelixToolkit.Wpf.SharpDX.PhongMaterial;
using WpfMesh = System.Windows.Media.Media3D.MeshGeometry3D;

namespace ModelDesignerSharpDX.Services;

public sealed class WpfGeometryBridge : IDisposable
{
    private readonly ModelVisual3D source;
    private readonly Dictionary<Model3D, Element3D> models = new();
    private readonly Dictionary<ModelVisual3D, GroupModel3D> visuals = new();
    private readonly Dictionary<WpfMesh, Mesh> meshes = new();
    private readonly Dictionary<System.Windows.Media.Media3D.Material, Material> materials = new();
    private readonly Dictionary<object, GeometryModel3D> hits = new();
    private readonly Dictionary<System.Windows.Media.Media3D.Material, System.IO.MemoryStream> textures = new();
    public GroupModel3D Root { get; } = new();
    public int MeshCount => hits.Count / 2;

    public WpfGeometryBridge(ModelVisual3D source)
    {
        this.source = source;
        Synchronize();
    }

    public GeometryModel3D? ResolveHit(object? hit)
    {
        return hit is not null && hits.TryGetValue(hit, out var model) ? model : null;
    }

    public void Synchronize()
    {
        var active = new HashSet<Model3D>();
        var activeVisuals = new HashSet<ModelVisual3D>();
        SyncVisual(source, Root, active, activeVisuals);
        foreach (var stale in models.Keys.Where(item => !active.Contains(item)).ToArray())
        {
            if (stale is GeometryModel3D && models[stale] is MeshGeometryModel3D mesh)
            {
                hits.Remove(mesh);
                hits.Remove(mesh.SceneNode);
            }
            models[stale].Dispose();
            models.Remove(stale);
        }
        foreach (var stale in visuals.Keys.Where(item => !activeVisuals.Contains(item)).ToArray())
        {
            visuals[stale].Dispose();
            visuals.Remove(stale);
        }
        var usedMaterials = active.OfType<GeometryModel3D>()
            .SelectMany(item => new[] { item.Material, item.BackMaterial }).ToHashSet();
        foreach (var stale in materials.Keys.Where(item => !usedMaterials.Contains(item)).ToArray())
        {
            materials.Remove(stale);
            if (textures.Remove(stale, out var texture))
            {
                texture.Dispose();
            }
        }
        var usedMeshes = active.OfType<GeometryModel3D>().Select(item => item.Geometry).ToHashSet();
        foreach (var stale in meshes.Keys.Where(item => !usedMeshes.Contains(item)).ToArray())
        {
            meshes.Remove(stale);
        }
    }

    private void SyncVisual(ModelVisual3D visual, GroupModel3D target, HashSet<Model3D> active, HashSet<ModelVisual3D> activeVisuals)
    {
        activeVisuals.Add(visual);
        target.Transform = visual.Transform;
        var children = new List<Element3D>();
        if (visual.Content is not null && visual.Content is not Light)
        {
            children.Add(SyncModel(visual.Content, active));
        }
        foreach (var child in visual.Children.OfType<ModelVisual3D>())
        {
            if (!visuals.TryGetValue(child, out var group))
            {
                group = new GroupModel3D();
                visuals.Add(child, group);
            }
            SyncVisual(child, group, active, activeVisuals);
            children.Add(group);
        }
        SetChildren(target, children);
    }

    private Element3D SyncModel(Model3D model, HashSet<Model3D> active)
    {
        active.Add(model);
        if (model is Model3DGroup sourceGroup)
        {
            if (!models.TryGetValue(model, out var existing))
            {
                existing = new GroupModel3D();
                models.Add(model, existing);
            }
            var group = (GroupModel3D)existing;
            group.Transform = model.Transform;
            SetChildren(group, sourceGroup.Children.Where(item => item is not Light).Select(item => SyncModel(item, active)).ToList());
            return group;
        }
        if (model is not GeometryModel3D geometry || (geometry.Geometry is not null && geometry.Geometry is not WpfMesh))
        {
            throw new NotSupportedException("The room bridge supports mesh geometry and model groups.");
        }
        if (!models.TryGetValue(model, out var element))
        {
            element = new MeshGeometryModel3D();
            models.Add(model, element);
            hits.Add(element, geometry);
            hits.Add(element.SceneNode, geometry);
        }
        var mesh = (MeshGeometryModel3D)element;
        if (geometry.Geometry is not WpfMesh sourceMesh || sourceMesh.Positions is not { Count: > 0 })
        {
            mesh.Geometry = null;
            mesh.Transform = model.Transform;
            return mesh;
        }
        if (!meshes.TryGetValue(sourceMesh, out var native))
        {
            native = new Mesh
            {
                Positions = new Vector3Collection(sourceMesh.Positions.Select(point => new Vector3((float)point.X, (float)point.Y, (float)point.Z))),
                Indices = new IntCollection(sourceMesh.TriangleIndices is { Count: > 0 } indices ? indices : Enumerable.Range(0, sourceMesh.Positions.Count)),
                Normals = sourceMesh.Normals is { Count: > 0 } normals ? new Vector3Collection(normals.Select(normal => new Vector3((float)normal.X, (float)normal.Y, (float)normal.Z))) : null,
                TextureCoordinates = sourceMesh.TextureCoordinates is { Count: > 0 } coordinates ? new Vector2Collection(coordinates.Select(point => new Vector2((float)point.X, (float)point.Y))) : null
            };
            if (native.Normals is null || native.Normals.Count != native.Positions.Count)
            {
                native.UpdateNormals();
            }
            meshes.Add(sourceMesh, native);
        }
        mesh.Geometry = native;
        mesh.Material = ConvertMaterial(geometry.Material ?? geometry.BackMaterial);
        mesh.Transform = model.Transform;
        mesh.CullMode = geometry.BackMaterial is null ? SharpDX.Direct3D11.CullMode.Back : SharpDX.Direct3D11.CullMode.None;
        mesh.IsTransparent = mesh.Material is Material phong && phong.DiffuseColor.Alpha < 1;
        return mesh;
    }

    private Material ConvertMaterial(System.Windows.Media.Media3D.Material? sourceMaterial)
    {
        if (sourceMaterial is null)
        {
            return PhongMaterials.Gray;
        }
        if (materials.TryGetValue(sourceMaterial, out var cached))
        {
            return cached;
        }
        var diffuse = sourceMaterial as DiffuseMaterial ?? (sourceMaterial as MaterialGroup)?.Children.OfType<DiffuseMaterial>().FirstOrDefault();
        var brush = diffuse?.Brush;
        var color = (brush as SolidColorBrush)?.Color ?? Colors.White;
        var result = new Material
        {
            DiffuseColor = new Color4(color.ScR, color.ScG, color.ScB, color.ScA * (float)(brush?.Opacity ?? 1)),
            AmbientColor = new Color4(0.3f, 0.3f, 0.3f, 1)
        };
        if (brush is ImageBrush { ImageSource: BitmapSource bitmap })
        {
            var stream = new System.IO.MemoryStream();
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            encoder.Save(stream);
            stream.Position = 0;
            result.DiffuseMap = TextureModel.Create(stream);
            textures.Add(sourceMaterial, stream);
        }
        materials.Add(sourceMaterial, result);
        return result;
    }

    private static void SetChildren(GroupModel3D group, List<Element3D> children)
    {
        if (!group.Children.SequenceEqual(children))
        {
            group.Children.Clear();
            foreach (var child in children)
            {
                group.Children.Add(child);
            }
        }
    }

    public void Dispose()
    {
        Root.Dispose();
        models.Clear();
        visuals.Clear();
        hits.Clear();
        meshes.Clear();
        materials.Clear();
        foreach (var stream in textures.Values)
        {
            stream.Dispose();
        }
        textures.Clear();
    }
}





