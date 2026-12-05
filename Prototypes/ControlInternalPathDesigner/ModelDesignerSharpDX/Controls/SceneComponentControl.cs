using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Geometry;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;

namespace ModelDesignerSharpDX.Controls;

public sealed class SceneComponentControl : GroupModel3D
{
    public const string SimpleCarAssetReference = "builtin:car";
    private GroupModel3D? geometry;
    private ModelBackground? imported;
    public SceneComponentDefinition Definition { get; }
    public ModelDesignerSharpDX.Controls.Kiosk.Kiosk3D? Kiosk { get; private set; }
    public SceneComponentControl(SceneComponentDefinition definition)
    {
        Definition = definition;
        Name = "Component_" + definition.Id.ToString("N");
        Rebuild();
    }
    public void Rebuild()
    {
        var data = Definition;
        if (!SceneComponentPresets.Variants(data.Kind).Contains(data.Variant))
        {
            throw new ArgumentException("Unsupported component variant: " + data.Variant);
        }
        GroupModel3D replacement;
        ModelBackground? loaded = null;
        if (data.Kind == SceneComponentKind.Item && !string.IsNullOrWhiteSpace(data.ModelPath))
        {
            loaded = ModelBackground.Load(data.ModelPath, data.SourceYUp);
            replacement = loaded.Model;
        }
        else
        {
            replacement = data.Kind switch
            {
                SceneComponentKind.AirportKiosk => CreateKiosk(data),
                SceneComponentKind.SimpleCar => SimpleCarGeometry.Create(data),
                SceneComponentKind.Counter => CounterGeometry.Create(data),
                SceneComponentKind.Shelf => ShelfGeometry.Create(data),
                SceneComponentKind.Item => CreateItem(data),
                _ => throw new ArgumentOutOfRangeException(nameof(data.Kind))
            };
        }
        Children.Clear();
        geometry?.Dispose();
        imported = loaded;
        geometry = replacement;
        Children.Add(replacement);
    }
    private GroupModel3D CreateKiosk(SceneComponentDefinition data)
    {
        Kiosk = new ModelDesignerSharpDX.Controls.Kiosk.Kiosk3D
        {
            Width = data.Width,
            Depth = data.Depth,
            Height = data.Height,
            Shape = data.Variant switch
            {
                "Information" or "Cabinet" => KioskShape.Cabinet,
                "AngledTerminal" => KioskShape.AngledTerminal,
                _ => KioskShape.Pedestal
            },
            Destination = data.Destination,
            Cost = data.Cost
        };
        Kiosk.Rebuild();
        return Kiosk;
    }
    private static GroupModel3D CreateItem(SceneComponentDefinition data)
    {
        var result = new GroupModel3D();
        var color = data.Variant == "Blue" ? ComponentMesh.Material(0.1f, 0.35f, 0.72f) : data.Variant == "White" ? ComponentMesh.Material(0.88f, 0.9f, 0.92f) : ComponentMesh.Material(0.95f, 0.42f, 0.08f);
        ComponentMesh.Box(result, "PortableItem", 0, 0, data.Height / 2, data.Width, data.Depth, data.Height, color);
        var strap = ComponentMesh.Material(0.24f, 0.18f, 0.12f);
        ComponentMesh.Box(result, "PackageStrap", 0, 0, data.Height + 0.001, data.Width * 0.09, data.Depth, 0.002, strap);
        return result;
    }
    public Rect3D LocalBounds
    {
        get
        {
            if (imported is not null)
            {
                return imported.Bounds;
            }
            if (Kiosk is not null)
            {
                return Kiosk.LocalBounds;
            }
            double width = Definition.Width;
            double depth = Definition.Depth;
            double height = Definition.Height;
            if (Definition.Kind == SceneComponentKind.SimpleCar)
            {
                width *= 1.126;
                depth *= 1.045;
            }
            if (Definition.Kind == SceneComponentKind.Counter && Definition.Variant == "Airport")
            {
                height *= 1.18;
            }
            if (Definition.Kind == SceneComponentKind.Item)
            {
                height += 0.002;
            }
            return new Rect3D(-width / 2, -depth / 2, 0, width, depth, height);
        }
    }
    public Rect3D WorldBounds => Transform.TransformBounds(LocalBounds);
}
