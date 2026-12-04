using System.Windows.Media;
using HelixToolkit.Wpf.SharpDX;
using HelixToolkit.Maths;
using Color = System.Windows.Media.Color;
namespace ModelDesignerSharpDX.Controls;
internal sealed class DroneColorGroup
{
    private readonly List<PhongMaterial> materials = new();
    private Color color;
    public DroneColorGroup(Color color) => this.color = color;
    public Color Color
    {
        get => color;
        set
        {
            color = value;
            foreach (var material in materials)
                material.DiffuseColor = new Color4(value.ScR,value.ScG,value.ScB,1);
        }
    }
    public void Add(MeshGeometryModel3D model)
    {
        var material = (PhongMaterial)model.Material;
        materials.Add(material);
        material.DiffuseColor = new Color4(color.ScR,color.ScG,color.ScB,1);
    }
}
