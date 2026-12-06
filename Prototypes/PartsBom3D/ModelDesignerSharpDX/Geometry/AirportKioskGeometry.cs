using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Geometry;

public static class AirportKioskGeometry
{
    public static GroupModel3D Create(SceneComponentDefinition data)
    {
        var group = new GroupModel3D();
        double w = data.Width;
        double d = data.Depth;
        double h = data.Height;
        var shell = ComponentMesh.Material(0.75f, 0.79f, 0.83f);
        var dark = ComponentMesh.Material(0.08f, 0.1f, 0.14f);
        var blue = ComponentMesh.Material(0.05f, 0.42f, 0.75f);
        var screen = ComponentMesh.Material(0.24f, 0.8f, 0.95f);
        ComponentMesh.Box(group, "KioskFoot", 0, 0, h * 0.025, w, d, h * 0.05, dark);
        ComponentMesh.Box(group, "KioskPedestal", 0, d * 0.12, h * 0.4, w * 0.65, d * 0.7, h * 0.75, shell);
        ComponentMesh.Box(group, "KioskHead", 0, 0, h * 0.79, w * 0.95, d * 0.5, h * 0.39, shell);
        ComponentMesh.Box(group, "ScreenBezel", 0, -d * 0.257, h * 0.83, w * 0.79, d * 0.025, h * 0.22, dark);
        ComponentMesh.Box(group, "Touchscreen", 0, -d * 0.274, h * 0.83, w * 0.7, d * 0.012, h * 0.18, screen);
        for (int row = 0; row < 3; row++)
        {
            ComponentMesh.Box(group, "ScreenOption" + row, 0, -d * 0.283, h * (0.78 + row * 0.045), w * 0.52, d * 0.008, h * 0.015, blue);
        }
        ComponentMesh.Box(group, "PassportScanner", -w * 0.19, -d * 0.1, h * 0.65, w * 0.28, d * 0.58, h * 0.035, dark);
        ComponentMesh.Box(group, "TicketSlot", w * 0.2, -d * 0.25, h * 0.66, w * 0.23, d * 0.03, h * 0.015, dark);
        ComponentMesh.Box(group, "BrandPanel", 0, -d * 0.237, h * 0.31, w * 0.48, d * 0.02, h * 0.13, data.Variant == "Information" ? screen : blue);
        return group;
    }
}
