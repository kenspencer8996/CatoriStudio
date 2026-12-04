using System.IO;
using System.Windows.Media.Media3D;
using HelixToolkit.SharpDX;
using HelixToolkit.SharpDX.Assimp;
using HelixToolkit.Wpf.SharpDX;

namespace ModelDesignerSharpDX.Services;

public sealed class ModelBackground : IDisposable
{
    public GroupModel3D Model { get; }
    public HelixToolkitScene Scene { get; }
    public Rect3D Bounds { get; }

    private ModelBackground(HelixToolkitScene scene, bool sourceYUp)
    {
        Scene = scene;
        scene.Root.UpdateAllTransformMatrix();
        if (!scene.Root.TryGetBound(out var bounds))
        {
            throw new InvalidDataException("The scene model contains no bounded geometry.");
        }
        var imported = new SceneNodeGroupModel3D();
        imported.AddNode(scene.Root);
        Model = new GroupModel3D
        {
            Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), sourceYUp ? 90 : 0))
        };
        Model.Children.Add(imported);
        Bounds = Model.Transform.TransformBounds(new Rect3D(bounds.Minimum.X, bounds.Minimum.Y, bounds.Minimum.Z,
            bounds.Maximum.X - bounds.Minimum.X, bounds.Maximum.Y - bounds.Minimum.Y, bounds.Maximum.Z - bounds.Minimum.Z));
        if (Bounds.IsEmpty || !double.IsFinite(Bounds.SizeX + Bounds.SizeY + Bounds.SizeZ) || Bounds.SizeX + Bounds.SizeY + Bounds.SizeZ <= 0)
        {
            Model.Dispose();
            throw new InvalidDataException("The scene model has invalid bounds.");
        }
    }

    private ModelBackground(ModelDesignerSharpDX.Controls.Building3D building)
    {
        Scene = null!;
        Model = building;
        Bounds = building.LocalBounds;
    }

    private ModelBackground(ModelDesignerSharpDX.Controls.Street3D street)
    {
        Scene = null!;
        Model = street;
        Bounds = street.LocalBounds;
    }

    private ModelBackground(ModelDesignerSharpDX.Controls.IndustrialLot3D lot)
    {
        Scene = null!;
        Model = lot;
        Bounds = lot.LocalBounds;
    }

    public static ModelBackground Load(string path, bool sourceYUp)
    {
        ValidatePath(path);
        if (IndustrialLotDocument.IsLot(path))
        {
            return new ModelBackground(new ModelDesignerSharpDX.Controls.IndustrialLot3D(IndustrialLotDocument.Read(path)));
        }
        if (StreetDocument.IsStreet(path))
        {
            return new ModelBackground(new ModelDesignerSharpDX.Controls.Street3D(StreetDocument.Read(path)));
        }
        if (BuildingDocument.IsBuilding(path))
        {
            return new ModelBackground(new ModelDesignerSharpDX.Controls.Building3D(BuildingDocument.Read(path)));
        }
        if (CatoriInterfaces.CatoriDataPaths.Root == CatoriInterfaces.CatoriDataPaths.StudioRoot)
        {
            path = StudioModelLibrary.Import(path);
        }
        using var importer = new Importer();
        var scene = importer.Load(path) ?? throw new InvalidDataException("Scene model import failed: " + importer.ErrorCode);
        try
        {
            return new ModelBackground(scene, sourceYUp);
        }
        catch
        {
            scene.Root.Dispose();
            throw;
        }
    }

    public static void ValidatePath(string path)
    {
        if (IndustrialLotDocument.IsLot(path))
        {
            _ = IndustrialLotDocument.Read(path);
            return;
        }
        if (StreetDocument.IsStreet(path))
        {
            _ = StreetDocument.Read(path);
            return;
        }
        if (BuildingDocument.IsBuilding(path))
        {
            _ = BuildingDocument.Read(path);
            return;
        }
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            throw new InvalidDataException("Choose an existing OBJ or GLB model to fill this scene.");
        }
        if (!new[] { ".obj", ".glb" }.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("Scene background models must be OBJ or GLB files.");
        }
    }

    public void Dispose()
    {
        Model.Dispose();
    }
}
