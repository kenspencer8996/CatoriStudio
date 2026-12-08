using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Geometry;
using HelixToolkit.SharpDX;
using HelixToolkit.Maths;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.Controls;
public sealed class IndustrialLot3D : GroupModel3D
{
    public Rect3D LocalBounds { get; }
    public IndustrialLot3D(IndustrialLotDefinition definition)
    {
        IndustrialLotDocument.Validate(definition);
        LocalBounds = new Rect3D(-definition.Width / 2, -definition.Depth / 2, 0, definition.Width, definition.Depth, .2);
        var mesh = new MeshBuilder();
        mesh.AddBox(new System.Numerics.Vector3(0, 0, .1f), (float)definition.Width, (float)definition.Depth, .2f);
        var color = (System.Windows.Media.Color)ColorConverter.ConvertFromString(definition.Color);
        Children.Add(new MeshGeometryModel3D
        {
            Geometry = mesh.ToMeshGeometry3D(),
            CullMode = SharpDX.Direct3D11.CullMode.None,
            Material = new PhongMaterial
            {
                DiffuseColor = new Color4(color.R / 255f, color.G / 255f, color.B / 255f, 1),
                SpecularColor = new Color4(.02f, .02f, .02f, 1),
                SpecularShininess = 1
            }
        });
    }
}
